using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Localization;
using InventarioDespacho.WPF.Views.Dialogs;
using Microsoft.Win32;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la pantalla "Activos" (Features 1-3 del documento de código de
/// barras/fotos/asignación): elegir un producto Reutilizable con seguimiento
/// individual, listar/crear sus unidades, ver el detalle de una unidad (fotos +
/// historial de asignación), asignar/devolver, y generar etiquetas.
/// </summary>
public partial class AssetUnitsViewModel : ViewModelBase
{
    private readonly IAssetUnitService _assetUnitService;
    private readonly IProductService _productService;
    private readonly IPersonService _personService;
    private bool _loaded;

    public ObservableCollection<ProductDto> TrackedProducts { get; } = new();
    public ObservableCollection<AssetUnitRow> Units { get; } = new();
    public ObservableCollection<PersonDto> ActivePeople { get; } = new();
    public ObservableCollection<AssetUnitPhotoDto> DetailPhotos { get; } = new();
    public ObservableCollection<AssetAssignmentLogDto> DetailHistory { get; } = new();
    public ObservableCollection<AssetTimelineItemDto> Timeline { get; } = new();

    [ObservableProperty]
    private ProductDto? _selectedProduct;

    [ObservableProperty]
    private AssetUnitRow? _selectedUnit;

    [ObservableProperty]
    private string? _newAssetCode;

    [ObservableProperty]
    private string? _newNotes;

    [ObservableProperty]
    private PersonDto? _selectedPersonToAssign;

    [ObservableProperty]
    private string? _assignmentNotes;

    [ObservableProperty]
    private string? _statusMessage;

    public AssetUnitsViewModel(IAssetUnitService assetUnitService, IProductService productService, IPersonService personService)
    {
        _assetUnitService = assetUnitService;
        _productService = productService;
        _personService = personService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadProductsAsync();

        var people = await _personService.GetActiveAsync();
        ActivePeople.Clear();
        foreach (var person in people)
        {
            ActivePeople.Add(person);
        }

        _loaded = true;
    }

    [RelayCommand]
    private async Task LoadProductsAsync()
    {
        IsBusy = true;
        try
        {
            var products = await _productService.SearchAsync(searchText: null, categoryId: null, includeInactive: false);
            TrackedProducts.Clear();
            // Regla ya modelada en el dominio (documento: "no crear un mecanismo
            // nuevo"): solo tiene sentido crear AssetUnit para un Reutilizable
            // con seguimiento por unidad activado — filtrar acá evita que el
            // usuario elija "Pilas AA" (Consumible) y se encuentre con un error
            // recién al intentar crear la unidad.
            foreach (var product in products.Where(p => p.ProductType == ProductType.Reutilizable && p.TrackIndividualUnits))
            {
                TrackedProducts.Add(product);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedProductChanged(ProductDto? value)
    {
        SelectedUnit = null;
        DetailPhotos.Clear();
        DetailHistory.Clear();
        Timeline.Clear();
        _ = LoadUnitsAsync();
    }

    [RelayCommand]
    private async Task LoadUnitsAsync()
    {
        if (SelectedProduct is null)
        {
            Units.Clear();
            return;
        }

        IsBusy = true;
        try
        {
            // Recordar la selección previa por Id: reconstruir la colección crea
            // instancias nuevas de AssetUnitRow, así que la referencia vieja de
            // SelectedUnit quedaría "colgada" (no matchea ningún ítem del
            // ItemsSource) si no se reasigna explícitamente acá.
            var previousSelectedId = SelectedUnit?.Id;

            var units = await _assetUnitService.GetByProductAsync(SelectedProduct.Id);
            Units.Clear();
            foreach (var unit in units)
            {
                Units.Add(new AssetUnitRow(unit));
            }

            SelectedUnit = previousSelectedId is null
                ? null
                : Units.FirstOrDefault(u => u.Id == previousSelectedId);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedUnitChanged(AssetUnitRow? value)
    {
        _ = LoadDetailAsync();
    }

    private async Task LoadDetailAsync()
    {
        DetailPhotos.Clear();
        DetailHistory.Clear();
        Timeline.Clear();

        if (SelectedUnit is null)
        {
            return;
        }

        var assetId = SelectedUnit.Id;
        var result = await _assetUnitService.GetDetailAsync(assetId);
        if (SelectedUnit?.Id != assetId || !result.IsSuccess)
        {
            return;
        }

        foreach (var photo in result.Value.Photos)
        {
            DetailPhotos.Add(photo);
        }

        foreach (var log in result.Value.AssignmentHistory)
        {
            DetailHistory.Add(log);
        }
        foreach (var item in result.Value.Timeline) Timeline.Add(item);
    }

    [RelayCommand]
    private async Task CreateUnitAsync()
    {
        if (IsBusy) return;
        if (SelectedProduct is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var form = new AssetUnitFormDto(
                SelectedProduct.Id,
                string.IsNullOrWhiteSpace(NewAssetCode) ? null : NewAssetCode.Trim(),
                NewNotes);

            var result = await _assetUnitService.CreateAsync(form);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsCreateErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            NewAssetCode = null;
            NewNotes = null;
            StatusMessage = string.Format(Strings.Instance.AssetUnitsCreatedStatusTemplate, result.Value.AssetCode);
            await LoadUnitsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static CustodyEvidenceDto? CollectEvidence(string title, string assetCode, string custodian)
    {
        var dialog = new CustodyEvidenceWindow(title, assetCode, custodian)
        { Owner = System.Windows.Application.Current.MainWindow };
        return dialog.ShowDialog() == true ? dialog.Evidence : null;
    }

    [RelayCommand]
    private async Task AssignAsync()
    {
        var unit = SelectedUnit;
        var person = SelectedPersonToAssign;
        if (IsBusy || unit is null || person is null) return;
        if (unit.Dto.AssignedPersonId == person.Id)
        {
            System.Windows.MessageBox.Show("O ativo já está atribuído a esta pessoa.");
            return;
        }
        IsBusy = true;
        try
        {
            CustodyEvidenceDto? previousReturn = null;
            if (unit.Dto.AssignedPersonId is not null)
            {
                previousReturn = CollectEvidence("1/2 — Devolução da custódia anterior", unit.AssetCode, unit.AssignedPersonName ?? "Responsável anterior");
                if (previousReturn is null) return;
            }
            var delivery = CollectEvidence(previousReturn is null ? "Entrega em custódia" : "2/2 — Nova entrega em custódia", unit.AssetCode, $"{person.FirstName} {person.LastName}");
            if (delivery is null) return;
            var result = await _assetUnitService.AssignToPersonAsync(unit.Id, person.Id, AssignmentNotes, delivery, previousReturn);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsAssignErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }
            AssignmentNotes = null;
            SelectedPersonToAssign = null;
            StatusMessage = Strings.Instance.AssetUnitsAssignedStatus;
            await LoadUnitsAsync();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Falha ao confirmar operação patrimonial do ativo {AssetId}", unit.Id);
            System.Windows.MessageBox.Show("Não foi possível confirmar a operação. Verifique o histórico antes de tentar novamente.", "Operação patrimonial", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            try { await LoadUnitsAsync(); }
            catch (Exception reloadError) { Serilog.Log.Error(reloadError, "Falha ao atualizar a lista de ativos"); }
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ReturnAsync()
    {
        var unit = SelectedUnit;
        if (IsBusy || unit is null) return;
        if (unit.Dto.AssignedPersonId is null)
        {
            System.Windows.MessageBox.Show("O ativo não está em custódia.");
            return;
        }
        IsBusy = true;
        try
        {
            var evidence = CollectEvidence("Devolução de custódia", unit.AssetCode, unit.AssignedPersonName ?? "Responsável anterior");
            if (evidence is null) return;
            var result = await _assetUnitService.ReturnAsync(unit.Id, AssignmentNotes, evidence);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsReturnErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }
            AssignmentNotes = null;
            StatusMessage = Strings.Instance.AssetUnitsReturnedStatus;
            await LoadUnitsAsync();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Falha ao confirmar operação patrimonial do ativo {AssetId}", unit.Id);
            System.Windows.MessageBox.Show("Não foi possível confirmar a operação. Verifique o histórico antes de tentar novamente.", "Operação patrimonial", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            try { await LoadUnitsAsync(); }
            catch (Exception reloadError) { Serilog.Log.Error(reloadError, "Falha ao atualizar a lista de ativos"); }
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RetireUnitAsync()
    {
        var unit = SelectedUnit;
        if (IsBusy || unit is null) return;
        var confirmation = System.Windows.MessageBox.Show($"Registrar a baixa patrimonial de {unit.AssetCode}? O histórico e as fotografias serão preservados.",
            "Baixa patrimonial", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);
        if (confirmation != System.Windows.MessageBoxResult.Yes) return;
        IsBusy = true;
        try
        {
            var result = await _assetUnitService.RetireAsync(unit.Id);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, "Baixa patrimonial", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }
            StatusMessage = "Baixa patrimonial registrada.";
            await LoadUnitsAsync();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Falha ao confirmar operação patrimonial do ativo {AssetId}", unit.Id);
            System.Windows.MessageBox.Show("Não foi possível confirmar a operação. Verifique o histórico antes de tentar novamente.", "Operação patrimonial", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            try { await LoadUnitsAsync(); }
            catch (Exception reloadError) { Serilog.Log.Error(reloadError, "Falha ao atualizar a lista de ativos"); }
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task AddPhotoAsync()
    {
        if (IsBusy) return;
        if (SelectedUnit is null)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Filter = $"{Strings.Instance.AssetUnitsImageFilterLabel} (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            Title = Strings.Instance.AssetUnitsSelectPhotoDialogTitle
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _assetUnitService.AddPhotoAsync(SelectedUnit.Id, dialog.FileName, null);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsPhotoAttachErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.AssetUnitsPhotoAttachedStatus;
            // Recarga completa (unidades + detalle) en vez de solo insertar en
            // DetailPhotos: así el PhotoCount de la grilla también queda al día,
            // con una única fuente de verdad (el servicio) en vez de mantener
            // dos copias del mismo dato sincronizadas a mano.
            await LoadUnitsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemovePhotoAsync(AssetUnitPhotoDto? photo)
    {
        if (IsBusy) return;
        if (photo is null)
        {
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            Strings.Instance.AssetUnitsRemovePhotoConfirmMessage,
            Strings.Instance.AssetUnitsRemovePhotoConfirmTitle,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _assetUnitService.RemovePhotoAsync(photo.Id);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsRemovePhotoErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.AssetUnitsPhotoRemovedStatus;
            await LoadUnitsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteUnitAsync()
    {
        if (IsBusy) return;
        if (SelectedUnit is null)
        {
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            string.Format(Strings.Instance.AssetUnitsDeleteConfirmTemplate, SelectedUnit.Dto.AssetCode),
            Strings.Instance.AssetUnitsDeleteConfirmTitle,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _assetUnitService.DeleteAsync(SelectedUnit.Id);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.AssetUnitsDeleteErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.AssetUnitsDeletedStatus;
            SelectedUnit = null;
            await LoadUnitsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ViewEvidence(AssetUnitPhotoDto? photo)
    {
        if (photo is null) return;
        try
        {
            using var stream = System.IO.File.OpenRead(photo.FullPath);
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            var image = new System.Windows.Controls.Image { Source = bitmap, Stretch = System.Windows.Media.Stretch.Uniform };
            var window = new System.Windows.Window
            {
                Title = "Evidência fotográfica", Owner = System.Windows.Application.Current.MainWindow,
                Width = 800, Height = 600, WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner,
                Content = image
            };
            window.ShowDialog();
        }
        catch (Exception)
        {
            System.Windows.MessageBox.Show("Não foi possível abrir a fotografia. Verifique o armazenamento de evidências.");
        }
    }

    [RelayCommand]
    private void GenerateLabels()
    {
        // Si hay unidades tildadas con el checkbox de la grilla, se imprimen
        // esas (impresión en lote); si no, se genera la etiqueta de la unidad
        // actualmente seleccionada — así un solo botón cubre tanto "imprimir
        // esta" como "imprimir varias" sin necesitar dos botones distintos.
        var selected = Units.Where(u => u.IsSelectedForPrint).Select(u => u.Dto).ToList();

        if (selected.Count == 0 && SelectedUnit is not null)
        {
            selected = new List<AssetUnitDto> { SelectedUnit.Dto };
        }

        if (selected.Count == 0)
        {
            System.Windows.MessageBox.Show(Strings.Instance.AssetUnitsNothingToPrintMessage, Strings.Instance.AssetUnitsNothingToPrintTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            return;
        }

        var window = new AssetBarcodeWindow(selected)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}
