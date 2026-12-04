using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la ventana principal: controla el sidebar de navegación y qué
/// ViewModel se muestra en el área de contenido. La Vista asocia cada tipo de
/// ViewModel a su UserControl mediante DataTemplates (ver App.xaml).
/// A partir de la Fase 9 se agrega la comparación de períodos con variación %.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly CategoriesViewModel _categoriesViewModel;
    private readonly ProductsViewModel _productsViewModel;
    private readonly InventoryViewModel _inventoryViewModel;
    private readonly ConsumptionViewModel _consumptionViewModel;
    private readonly PersonsViewModel _personsViewModel;
    private readonly PersonConsumptionViewModel _personConsumptionViewModel;
    private readonly SuppliersViewModel _suppliersViewModel;
    private readonly PurchasesViewModel _purchasesViewModel;
    private readonly ComparisonViewModel _comparisonViewModel;
    private readonly PredictionViewModel _predictionViewModel;
    private readonly CalendarViewModel _calendarViewModel;
    private readonly ReportsViewModel _reportsViewModel;
    private readonly BackupViewModel _backupViewModel;
    private readonly SupplyRequestsViewModel _supplyRequestsViewModel;
    private readonly AssetUnitsViewModel _assetUnitsViewModel;
    private readonly AssetCatalogViewModel _assetCatalogViewModel;
    private readonly RemotePanelViewModel _remotePanelViewModel;
    private readonly SettingsViewModel _settingsViewModel;

    [ObservableProperty]
    private ViewModelBase _currentViewModel;

    public MainViewModel(
        DashboardViewModel dashboardViewModel,
        CategoriesViewModel categoriesViewModel,
        ProductsViewModel productsViewModel,
        InventoryViewModel inventoryViewModel,
        ConsumptionViewModel consumptionViewModel,
        PersonsViewModel personsViewModel,
        PersonConsumptionViewModel personConsumptionViewModel,
        SuppliersViewModel suppliersViewModel,
        PurchasesViewModel purchasesViewModel,
        ComparisonViewModel comparisonViewModel,
        PredictionViewModel predictionViewModel,
        CalendarViewModel calendarViewModel,
        ReportsViewModel reportsViewModel,
        BackupViewModel backupViewModel,
        SupplyRequestsViewModel supplyRequestsViewModel,
        AssetUnitsViewModel assetUnitsViewModel,
        AssetCatalogViewModel assetCatalogViewModel,
        RemotePanelViewModel remotePanelViewModel,
        SettingsViewModel settingsViewModel)
    {
        _dashboardViewModel = dashboardViewModel;
        _categoriesViewModel = categoriesViewModel;
        _productsViewModel = productsViewModel;
        _inventoryViewModel = inventoryViewModel;
        _consumptionViewModel = consumptionViewModel;
        _personsViewModel = personsViewModel;
        _personConsumptionViewModel = personConsumptionViewModel;
        _suppliersViewModel = suppliersViewModel;
        _purchasesViewModel = purchasesViewModel;
        _comparisonViewModel = comparisonViewModel;
        _predictionViewModel = predictionViewModel;
        _calendarViewModel = calendarViewModel;
        _reportsViewModel = reportsViewModel;
        _backupViewModel = backupViewModel;
        _supplyRequestsViewModel = supplyRequestsViewModel;
        _assetUnitsViewModel = assetUnitsViewModel;
        _assetCatalogViewModel = assetCatalogViewModel;
        _remotePanelViewModel = remotePanelViewModel;
        _settingsViewModel = settingsViewModel;

        // El Dashboard pasa a ser la pantalla de arranque (sección 13): es el
        // primer vistazo general que el usuario espera ver al abrir la app.
        _currentViewModel = _dashboardViewModel;
    }

    [RelayCommand]
    private async Task ShowDashboardAsync()
    {
        CurrentViewModel = _dashboardViewModel;
        await _dashboardViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowInventoryAsync()
    {
        CurrentViewModel = _inventoryViewModel;
        await _inventoryViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowConsumptionAsync()
    {
        CurrentViewModel = _consumptionViewModel;
        await _consumptionViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowPersonsAsync()
    {
        CurrentViewModel = _personsViewModel;
        await _personsViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowPersonConsumptionAsync()
    {
        CurrentViewModel = _personConsumptionViewModel;
        await _personConsumptionViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowSuppliersAsync()
    {
        CurrentViewModel = _suppliersViewModel;
        await _suppliersViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowPurchasesAsync()
    {
        CurrentViewModel = _purchasesViewModel;
        await _purchasesViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowComparisonAsync()
    {
        CurrentViewModel = _comparisonViewModel;
        await _comparisonViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowPredictionAsync()
    {
        CurrentViewModel = _predictionViewModel;
        await _predictionViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowCalendarAsync()
    {
        CurrentViewModel = _calendarViewModel;
        await _calendarViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowReportsAsync()
    {
        CurrentViewModel = _reportsViewModel;
        await _reportsViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowCategoriesAsync()
    {
        CurrentViewModel = _categoriesViewModel;
        await _categoriesViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowProductsAsync()
    {
        CurrentViewModel = _productsViewModel;
        await _productsViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowBackupAsync()
    {
        CurrentViewModel = _backupViewModel;
        await _backupViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowSupplyRequestsAsync()
    {
        CurrentViewModel = _supplyRequestsViewModel;
        await _supplyRequestsViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowAssetUnitsAsync()
    {
        CurrentViewModel = _assetUnitsViewModel;
        await _assetUnitsViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowAssetCatalogAsync()
    {
        CurrentViewModel = _assetCatalogViewModel;
        await _assetCatalogViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowRemotePanelAsync()
    {
        CurrentViewModel = _remotePanelViewModel;
        await _remotePanelViewModel.EnsureLoadedAsync();
    }

    [RelayCommand]
    private async Task ShowSettingsAsync()
    {
        CurrentViewModel = _settingsViewModel;
        await _settingsViewModel.EnsureLoadedAsync();
    }
}
