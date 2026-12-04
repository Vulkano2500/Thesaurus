using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

public partial class CategoriesViewModel : ViewModelBase
{
    private readonly ICategoryService _categoryService;
    private bool _loaded;

    public ObservableCollection<CategoryDto> Categories { get; } = new();

    [ObservableProperty]
    private CategoryDto? _selectedCategory;

    public CategoriesViewModel(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>Carga solo la primera vez que se navega a esta pantalla; Refresh recarga siempre.</summary>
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
        ErrorMessage = null;
        try
        {
            var categories = await _categoryService.GetActiveAsync();

            Categories.Clear();
            foreach (var category in categories)
            {
                Categories.Add(category);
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
        var dialog = new CategoryEditWindow(_categoryService, existingCategory: null, availableParents: Categories)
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
        if (SelectedCategory is null)
        {
            return;
        }

        var dialog = new CategoryEditWindow(_categoryService, SelectedCategory, availableParents: Categories)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task DeactivateAsync()
    {
        if (SelectedCategory is null)
        {
            return;
        }

        var confirmed = System.Windows.MessageBox.Show(
            $"¿Desactivar la categoría \"{SelectedCategory.Name}\"? Podrá reactivarla más adelante desde la base de datos si hace falta.",
            "Confirmar desactivación",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (confirmed != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _categoryService.DeactivateAsync(SelectedCategory.Id);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            System.Windows.MessageBox.Show(result.Error, "No se pudo desactivar", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        await LoadAsync();
    }
}
