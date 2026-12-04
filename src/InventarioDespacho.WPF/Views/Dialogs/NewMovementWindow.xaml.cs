using System.Globalization;
using System.Windows;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Views.Dialogs;

public partial class NewMovementWindow : Window
{
    private readonly IInventoryMovementService _movementService;

    private record MovementTypeOption(MovementType Value, string Label)
    {
        public override string ToString() => Label;
    }

    // El Consumo multi-producto tiene su propia pantalla dedicada (Fase 5) y no se
    // ofrece aquí — este formulario es para los demás tipos (sección 8).
    //
    // Se arma en un método (no como campo estático) para que tome el idioma
    // ACTUAL cada vez que se abre el diálogo — un campo "static readonly"
    // fijaría los labels en el idioma que estaba activo la primera vez que se
    // usó la clase, sin importar cambios posteriores.
    private static MovementTypeOption[] BuildMovementTypeOptions() => new[]
    {
        new MovementTypeOption(MovementType.Entrada, Strings.Instance.MovementTypeEntrada),
        new MovementTypeOption(MovementType.Perdida, Strings.Instance.MovementTypePerdida),
        new MovementTypeOption(MovementType.AjustePositivo, Strings.Instance.MovementTypeAjustePositivo),
        new MovementTypeOption(MovementType.AjusteNegativo, Strings.Instance.MovementTypeAjusteNegativo),
        new MovementTypeOption(MovementType.Devolucion, Strings.Instance.MovementTypeDevolucion),
        new MovementTypeOption(MovementType.Descarte, Strings.Instance.MovementTypeDescarte)
    };

    public NewMovementWindow(
        IInventoryMovementService movementService,
        IReadOnlyList<ProductStockDto> products,
        IReadOnlyList<PersonDto> people,
        int? preselectedProductId)
    {
        InitializeComponent();

        _movementService = movementService;

        Title = Strings.Instance.MovementDialogTitle;

        ProductComboBox.ItemsSource = products;
        ProductComboBox.SelectedItem = preselectedProductId is null
            ? products.FirstOrDefault()
            : products.FirstOrDefault(p => p.ProductId == preselectedProductId);

        MovementTypeComboBox.ItemsSource = BuildMovementTypeOptions();
        MovementTypeComboBox.SelectedIndex = 0;

        PersonComboBox.ItemsSource = people;

        DatePicker.SelectedDate = DateTime.Today;

        UpdateCurrentStockLabel();
    }

    private void OnProductChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e) =>
        UpdateCurrentStockLabel();

    private void UpdateCurrentStockLabel()
    {
        if (ProductComboBox.SelectedItem is ProductStockDto product)
        {
            CurrentStockTextBlock.Text = $"{Strings.Instance.MovementDialogCurrentStockPrefix}{product.CurrentStock:0.############################} {product.UnitAbbreviation}";
        }
        else
        {
            CurrentStockTextBlock.Text = string.Empty;
        }
    }

    private async void OnRegisterClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        var product = ProductComboBox.SelectedItem as ProductStockDto;
        var movementTypeOption = MovementTypeComboBox.SelectedItem as MovementTypeOption;

        if (product is null || movementTypeOption is null)
        {
            ErrorTextBlock.Text = Strings.Instance.MovementDialogSelectProductAndTypeError;
            return;
        }

        if (!decimal.TryParse(QuantityTextBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity))
        {
            ErrorTextBlock.Text = Strings.Instance.MovementDialogInvalidQuantityError;
            return;
        }

        var form = new MovementFormDto(
            product.ProductId,
            movementTypeOption.Value,
            quantity,
            DatePicker.SelectedDate ?? DateTime.Today,
            (PersonComboBox.SelectedItem as PersonDto)?.Id,
            string.IsNullOrWhiteSpace(ReasonTextBox.Text) ? null : ReasonTextBox.Text,
            string.IsNullOrWhiteSpace(NotesTextBox.Text) ? null : NotesTextBox.Text);

        var result = await _movementService.RegisterAsync(form);

        if (!result.IsSuccess)
        {
            ErrorTextBlock.Text = result.Error;
            return;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
