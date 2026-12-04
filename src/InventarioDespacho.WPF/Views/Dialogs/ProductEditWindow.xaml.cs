using System.Globalization;
using System.Windows;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Views.Dialogs;

/// <summary>
/// Diálogo de alta/edición de producto. Igual que CategoryEditWindow, usa
/// code-behind simple en vez de un ViewModel propio — ver justificación allí.
///
/// El stock SIEMPRE se calcula sumando InventoryMovement (ver
/// ProductStockCalculator) — el producto en sí no guarda una cantidad. Por eso,
/// al crear un producto que ya tiene existencias (ej. "ya hay 20 laptops"), el
/// campo "stock inicial" de este diálogo no es un campo del producto: dispara,
/// recién después de crear el producto con éxito, UNA de estas dos acciones —
/// nunca ambas — según si el producto rastrea unidades individuales:
///   - Reutilizable + rastreo activado: crea esa cantidad de AssetUnit (cada
///     una con su código autogenerado), igual que tocar "Crear unidad" N veces
///     en la pantalla Activos — así cada unidad queda inventariada por
///     separado, tal como se pidió.
///   - Cualquier otro caso: registra un único movimiento de tipo Entrada por
///     esa cantidad, igual que un alta manual desde Inventario.
/// </summary>
public partial class ProductEditWindow : Window
{
    private readonly IProductService _productService;
    private readonly IProductUnitService _unitService;
    private readonly IInventoryMovementService _movementService;
    private readonly IAssetUnitService _assetUnitService;
    private readonly int? _productId;

    public ProductEditWindow(
        IProductService productService,
        IProductUnitService unitService,
        IInventoryMovementService movementService,
        IAssetUnitService assetUnitService,
        IEnumerable<CategoryDto> categories,
        int? productId)
    {
        InitializeComponent();

        _productService = productService;
        _unitService = unitService;
        _movementService = movementService;
        _assetUnitService = assetUnitService;
        _productId = productId;

        Title = productId is null ? Strings.Instance.ProductDialogTitleNew : Strings.Instance.ProductDialogTitleEdit;

        CategoryComboBox.ItemsSource = categories.ToList();

        // El campo de stock inicial solo aplica al crear — al editar un
        // producto ya existente, el stock se toca por Inventario/Activos, no
        // desde acá (ver el comentario de la clase).
        var showInitialStock = productId is null;
        InitialStockLabel.Visibility = showInitialStock ? Visibility.Visible : Visibility.Collapsed;
        InitialStockTextBox.Visibility = showInitialStock ? Visibility.Visible : Visibility.Collapsed;
        InitialStockHintText.Visibility = showInitialStock ? Visibility.Visible : Visibility.Collapsed;
        UpdateInitialStockLabels();

        Loaded += OnLoadedAsync;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        var units = await _unitService.GetActiveAsync();
        UnitComboBox.ItemsSource = units;
        // Misma lista de unidades para la presentación (kg/g/L/unidad/etc.) —
        // no hace falta un catálogo aparte, es el mismo concepto de "unidad de
        // medida" que ya existe.
        PresentationUnitComboBox.ItemsSource = units;

        if (_productId is not null)
        {
            var result = await _productService.GetForEditAsync(_productId.Value);
            if (!result.IsSuccess)
            {
                ErrorTextBlock.Text = result.Error;
                return;
            }

            Populate(result.Value, units);
        }
    }

    private void Populate(ProductFormDto form, IReadOnlyList<ProductUnitDto> units)
    {
        SkuTextBox.Text = form.Sku;
        NameTextBox.Text = form.Name;
        DescriptionTextBox.Text = form.Description;

        CategoryComboBox.SelectedItem = ((IEnumerable<CategoryDto>)CategoryComboBox.ItemsSource)
            .FirstOrDefault(c => c.Id == form.CategoryId);

        UnitComboBox.SelectedItem = units.FirstOrDefault(u => u.Id == form.BaseUnitId);

        if (form.PresentationSize is not null)
        {
            PresentationSizeTextBox.Text = form.PresentationSize.Value.ToString(CultureInfo.CurrentCulture);
            PresentationUnitComboBox.SelectedItem = units.FirstOrDefault(u => u.Id == form.PresentationUnitId);
        }

        if (form.ProductType == ProductType.Reutilizable)
        {
            ReutilizableRadioButton.IsChecked = true;
        }
        else
        {
            ConsumibleRadioButton.IsChecked = true;
        }

        TrackIndividualUnitsCheckBox.IsChecked = form.TrackIndividualUnits;

        MinStockTextBox.Text = form.MinStock.ToString("0.############################", CultureInfo.CurrentCulture);
        RecommendedStockTextBox.Text = form.RecommendedStock.ToString("0.############################", CultureInfo.CurrentCulture);
        MaxStockTextBox.Text = form.MaxStock.ToString("0.############################", CultureInfo.CurrentCulture);
        PriceTextBox.Text = form.CurrentPrice.ToString(CultureInfo.CurrentCulture);

        BrandTextBox.Text = form.Brand;
        ModelTextBox.Text = form.Model;
        LocationTextBox.Text = form.Location;

        if (form.ExpirationDate is not null)
        {
            HasExpirationCheckBox.IsChecked = true;
            ExpirationDatePicker.IsEnabled = true;
            ExpirationDatePicker.SelectedDate = form.ExpirationDate;
        }
    }

    private void OnProductTypeChanged(object sender, RoutedEventArgs e)
    {
        // El RadioButton "Consumible" tiene IsChecked="True" en el XAML, lo cual
        // dispara este evento durante InitializeComponent(), antes de que el
        // parser haya asignado ReutilizableRadioButton o TrackIndividualUnitsCheckBox
        // (se declaran después en el XAML). En ese punto todavía son null.
        if (ReutilizableRadioButton is null || TrackIndividualUnitsCheckBox is null)
        {
            return;
        }

        // "Controlar unidades individuales" solo tiene sentido para reutilizables
        // (sección 7 del documento de arquitectura): un consumible no tiene "unidades"
        // identificables, se mide por cantidad.
        var isReutilizable = ReutilizableRadioButton.IsChecked == true;
        TrackIndividualUnitsCheckBox.IsEnabled = isReutilizable;
        if (!isReutilizable)
        {
            TrackIndividualUnitsCheckBox.IsChecked = false;
        }

        UpdateInitialStockLabels();
    }

    private void OnTrackUnitsChanged(object sender, RoutedEventArgs e) => UpdateInitialStockLabels();

    /// <summary>
    /// El campo de stock inicial cambia de sentido según si el producto rastrea
    /// unidades individuales — ver el comentario de la clase. Null-safe porque,
    /// igual que en OnProductTypeChanged, el parser puede disparar el evento
    /// Checked/Unchecked del checkbox antes de que estos controles existan.
    /// </summary>
    private void UpdateInitialStockLabels()
    {
        if (InitialStockLabel is null || InitialStockHintText is null)
        {
            return;
        }

        var tracksUnits = TrackIndividualUnitsCheckBox?.IsChecked == true;
        InitialStockLabel.Text = tracksUnits
            ? Strings.Instance.ProductDialogInitialStockLabelUnits
            : Strings.Instance.ProductDialogInitialStockLabelConsumable;
        InitialStockHintText.Text = tracksUnits
            ? Strings.Instance.ProductDialogInitialStockHintUnits
            : Strings.Instance.ProductDialogInitialStockHintConsumable;
    }

    private void OnHasExpirationChanged(object sender, RoutedEventArgs e)
    {
        ExpirationDatePicker.IsEnabled = HasExpirationCheckBox.IsChecked == true;
        if (ExpirationDatePicker.IsEnabled == false)
        {
            ExpirationDatePicker.SelectedDate = null;
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        if (!TryParseDecimal(MinStockTextBox.Text, out var minStock) ||
            !TryParseDecimal(RecommendedStockTextBox.Text, out var recommendedStock) ||
            !TryParseDecimal(MaxStockTextBox.Text, out var maxStock) ||
            !TryParseDecimal(PriceTextBox.Text, out var price))
        {
            ErrorTextBlock.Text = Strings.Instance.ProductDialogInvalidStockPriceError;
            return;
        }

        var category = CategoryComboBox.SelectedItem as CategoryDto;
        var unit = UnitComboBox.SelectedItem as ProductUnitDto;

        if (category is null || unit is null)
        {
            ErrorTextBlock.Text = Strings.Instance.ProductDialogSelectCategoryAndUnitError;
            return;
        }

        // Presentación (ej. "café — paquete de 250 g"): opcional. Vacío el campo
        // de tamaño = sin presentación, sin importar qué haya seleccionado en el
        // combo de unidad — misma convención de "campo vacío = null" que el resto
        // del formulario.
        decimal? presentationSize = null;
        int? presentationUnitId = null;
        var presentationUnit = PresentationUnitComboBox.SelectedItem as ProductUnitDto;
        if (!string.IsNullOrWhiteSpace(PresentationSizeTextBox.Text))
        {
            if (!TryParseDecimal(PresentationSizeTextBox.Text, out var parsedSize) || parsedSize <= 0)
            {
                ErrorTextBlock.Text = Strings.Instance.ProductDialogInvalidPresentationSizeError;
                return;
            }

            if (presentationUnit is null)
            {
                ErrorTextBlock.Text = Strings.Instance.ProductDialogPresentationSizeWithoutUnitError;
                return;
            }

            presentationSize = parsedSize;
            presentationUnitId = presentationUnit.Id;
        }

        var tracksUnits = TrackIndividualUnitsCheckBox.IsChecked == true;

        // Solo se valida/usa al crear (InitialStockTextBox está oculto al
        // editar, pero igual está deshabilitado por construcción: _productId
        // no es null en ese caso, así que este bloque entero no corre).
        decimal initialStockQuantity = 0;
        var initialUnitsCount = 0;
        if (_productId is null)
        {
            if (tracksUnits)
            {
                if (!int.TryParse(InitialStockTextBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out initialUnitsCount) || initialUnitsCount < 0)
                {
                    ErrorTextBlock.Text = Strings.Instance.ProductDialogInvalidInitialUnitsError;
                    return;
                }
            }
            else if (!TryParseDecimal(InitialStockTextBox.Text, out initialStockQuantity) || initialStockQuantity < 0)
            {
                ErrorTextBlock.Text = Strings.Instance.ProductDialogInvalidInitialStockError;
                return;
            }
        }

        var form = new ProductFormDto(
            _productId,
            SkuTextBox.Text,
            NameTextBox.Text,
            string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text,
            category.Id,
            unit.Id,
            ReutilizableRadioButton.IsChecked == true ? ProductType.Reutilizable : ProductType.Consumible,
            tracksUnits,
            minStock,
            recommendedStock,
            maxStock,
            price,
            string.IsNullOrWhiteSpace(BrandTextBox.Text) ? null : BrandTextBox.Text,
            string.IsNullOrWhiteSpace(ModelTextBox.Text) ? null : ModelTextBox.Text,
            string.IsNullOrWhiteSpace(LocationTextBox.Text) ? null : LocationTextBox.Text,
            HasExpirationCheckBox.IsChecked == true ? ExpirationDatePicker.SelectedDate : null,
            presentationSize,
            presentationUnitId);

        var result = _productId is null
            ? await _productService.CreateAsync(form)
            : await _productService.UpdateAsync(form);

        if (!result.IsSuccess)
        {
            ErrorTextBlock.Text = result.Error;
            return;
        }

        // El producto ya se creó con éxito llegados a este punto — si falla el
        // stock inicial, se avisa pero NO se deshace la creación: es más simple
        // y predecible para la persona cargarlo después a mano (Inventario o
        // Activos) que intentar revertir el alta del producto.
        if (_productId is null)
        {
            if (tracksUnits && initialUnitsCount > 0)
            {
                for (var i = 0; i < initialUnitsCount; i++)
                {
                    var unitResult = await _assetUnitService.CreateAsync(new AssetUnitFormDto(result.Value.Id, null, null));
                    if (!unitResult.IsSuccess)
                    {
                        System.Windows.MessageBox.Show(
                            string.Format(Strings.Instance.ProductDialogInitialStockWarningTemplate, unitResult.Error),
                            Strings.Instance.ProductDialogInitialStockWarningTitle,
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Warning);
                        break;
                    }
                }
            }
            else if (!tracksUnits && initialStockQuantity > 0)
            {
                var movementResult = await _movementService.RegisterAsync(new MovementFormDto(
                    result.Value.Id, MovementType.Entrada, initialStockQuantity, DateTime.Now, null, Strings.Instance.ProductDialogInitialStockReason, null));

                if (!movementResult.IsSuccess)
                {
                    System.Windows.MessageBox.Show(
                        string.Format(Strings.Instance.ProductDialogInitialStockWarningTemplate, movementResult.Error),
                        Strings.Instance.ProductDialogInitialStockWarningTitle,
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Warning);
                }
            }
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static bool TryParseDecimal(string text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
}
