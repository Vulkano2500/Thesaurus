using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

public partial class ProductsViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IProductUnitService _unitService;
    private readonly IInventoryMovementService _movementService;
    private readonly IAssetUnitService _assetUnitService;
    private bool _loaded;

    public ObservableCollection<ProductDto> Products { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();

    [ObservableProperty]
    private ProductDto? _selectedProduct;

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private CategoryDto? _selectedCategoryFilter;

    [ObservableProperty]
    private bool _includeInactive;

    public ProductsViewModel(
        IProductService productService,
        ICategoryService categoryService,
        IProductUnitService unitService,
        IInventoryMovementService movementService,
        IAssetUnitService assetUnitService)
    {
        _productService = productService;
        _categoryService = categoryService;
        _unitService = unitService;
        _movementService = movementService;
        _assetUnitService = assetUnitService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadCategoriesAsync();
        await SearchAsync();
        _loaded = true;
    }

    private async Task LoadCategoriesAsync()
    {
        var categories = await _categoryService.GetActiveAsync();
        Categories.Clear();
        foreach (var category in categories)
        {
            Categories.Add(category);
        }
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var products = await _productService.SearchAsync(SearchText, SelectedCategoryFilter?.Id, IncludeInactive);

            Products.Clear();
            foreach (var product in products)
            {
                Products.Add(product);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        if (Categories.Count == 0)
        {
            System.Windows.MessageBox.Show(
                "Primero debe crear al menos una categoría activa.",
                "No hay categorías",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
            return;
        }

        var dialog = new ProductEditWindow(_productService, _unitService, _movementService, _assetUnitService, Categories, productId: null)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await SearchAsync();
        }
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        if (SelectedProduct is null)
        {
            return;
        }

        var dialog = new ProductEditWindow(_productService, _unitService, _movementService, _assetUnitService, Categories, SelectedProduct.Id)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await SearchAsync();
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedProduct is null)
        {
            return;
        }

        var result = SelectedProduct.IsActive
            ? await _productService.DeactivateAsync(SelectedProduct.Id)
            : await _productService.ReactivateAsync(SelectedProduct.Id);

        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            System.Windows.MessageBox.Show(result.Error, "No se pudo completar la operación", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        await SearchAsync();
    }

    /// <summary>
    /// Borrado FÍSICO y permanente — distinto de <see cref="ToggleActiveAsync"/>
    /// (que solo desactiva). Pide una confirmación explícita aparte, con
    /// lenguaje que deja claro que esto no se puede deshacer, porque
    /// desactivar y eliminar tienen consecuencias muy distintas y no quiero
    /// que alguien las confunda por estar una al lado de la otra en la UI.
    /// </summary>
    [RelayCommand]
    private async Task DeletePermanentlyAsync()
    {
        if (SelectedProduct is null)
        {
            return;
        }

        var confirm = System.Windows.MessageBox.Show(
            $"¿Eliminar \"{SelectedProduct.Name}\" de forma PERMANENTE?\n\n" +
            "Esto no se puede deshacer. Solo es posible si el producto nunca tuvo movimientos, " +
            "compras, solicitudes ni unidades físicas registradas — si tuvo alguno, no se va a eliminar " +
            "y conviene desactivarlo en su lugar.",
            "Eliminar producto permanentemente",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning,
            System.Windows.MessageBoxResult.No);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _productService.DeletePermanentlyAsync(SelectedProduct.Id);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            System.Windows.MessageBox.Show(result.Error, "No se pudo eliminar", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        await SearchAsync();
    }
}
