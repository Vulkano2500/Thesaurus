using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

public partial class SuppliersViewModel : ViewModelBase
{
    private readonly ISupplierService _supplierService;
    private bool _loaded;

    public ObservableCollection<SupplierDto> Suppliers { get; } = new();

    [ObservableProperty]
    private SupplierDto? _selectedSupplier;

    public SuppliersViewModel(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var suppliers = await _supplierService.GetAllAsync();

            Suppliers.Clear();
            foreach (var supplier in suppliers)
            {
                Suppliers.Add(supplier);
            }

            _loaded = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        var dialog = new SupplierEditWindow(_supplierService)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        if (SelectedSupplier is null)
        {
            return;
        }

        var dialog = new SupplierEditWindow(_supplierService, SelectedSupplier)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedSupplier is null)
        {
            return;
        }

        var result = SelectedSupplier.IsActive
            ? await _supplierService.DeactivateAsync(SelectedSupplier.Id)
            : await _supplierService.ReactivateAsync(SelectedSupplier.Id);

        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            System.Windows.MessageBox.Show(result.Error, "No se pudo completar la operación", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        await LoadAsync();
    }
}
