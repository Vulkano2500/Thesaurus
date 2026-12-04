using System.Windows;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Views.Dialogs;

/// <summary>
/// Diálogo de alta/edición de categoría. No usa un ViewModel propio (a diferencia
/// de las pantallas principales): para un formulario de 3 campos, un code-behind
/// simple es más directo que introducir un ViewModel + DataTemplate solo para
/// este diálogo. Si el formulario crece en fases posteriores, se puede migrar.
/// </summary>
public partial class CategoryEditWindow : Window
{
    private readonly ICategoryService _categoryService;
    private readonly CategoryDto? _existingCategory;

    public CategoryEditWindow(ICategoryService categoryService, CategoryDto? existingCategory, IEnumerable<CategoryDto> availableParents)
    {
        InitializeComponent();

        _categoryService = categoryService;
        _existingCategory = existingCategory;

        Title = existingCategory is null ? Strings.Instance.CategoryDialogTitleNew : Strings.Instance.CategoryDialogTitleEdit;

        // Una categoría no puede ser su propia padre: se excluye de la lista al editar.
        var parentOptions = availableParents
            .Where(c => existingCategory is null || c.Id != existingCategory.Id)
            .ToList();

        ParentCategoryComboBox.ItemsSource = parentOptions;

        if (existingCategory is not null)
        {
            NameTextBox.Text = existingCategory.Name;
            DescriptionTextBox.Text = existingCategory.Description;
            ParentCategoryComboBox.SelectedItem = parentOptions.FirstOrDefault(c => c.Id == existingCategory.ParentCategoryId);
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        var form = new CategoryFormDto(
            _existingCategory?.Id,
            NameTextBox.Text,
            string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text,
            (ParentCategoryComboBox.SelectedItem as CategoryDto)?.Id);

        var result = _existingCategory is null
            ? await _categoryService.CreateAsync(form)
            : await _categoryService.UpdateAsync(form);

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
