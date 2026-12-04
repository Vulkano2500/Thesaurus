using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

public partial class InventoryViewModel : ViewModelBase
{
    private readonly IStockQueryService _stockService;
    private readonly IInventoryMovementService _movementService;
    private readonly ICategoryService _categoryService;
    private readonly IPersonService _personService;
    private bool _loaded;

    public ObservableCollection<ProductStockDto> Products { get; } = new();
    public ObservableCollection<CategoryDto> Categories { get; } = new();

    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private string? _searchText;

    [ObservableProperty]
    private CategoryDto? _selectedCategoryFilter;

    public InventoryViewModel(
        IStockQueryService stockService,
        IInventoryMovementService movementService,
        ICategoryService categoryService,
        IPersonService personService)
    {
        _stockService = stockService;
        _movementService = movementService;
        _categoryService = categoryService;
        _personService = personService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        var categories = await _categoryService.GetActiveAsync();
        Categories.Clear();
        foreach (var category in categories)
        {
            Categories.Add(category);
        }

        await SearchAsync();
        _loaded = true;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        IsBusy = true;
        try
        {
            var products = await _stockService.GetOverviewAsync(SearchText, SelectedCategoryFilter?.Id);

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
    private async Task RegisterMovementAsync()
    {
        // Todos los productos activos con su stock actual (no solo los que coinciden
        // con el filtro vigente), para poder registrar un movimiento de cualquier
        // producto sin tener que limpiar la búsqueda primero.
        var allProducts = await _stockService.GetOverviewAsync(searchText: null, categoryId: null);
        var people = await _personService.GetActiveAsync();

        var dialog = new NewMovementWindow(_movementService, allProducts, people, SelectedProduct?.ProductId)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await SearchAsync();
        }
    }
}
