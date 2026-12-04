using CommunityToolkit.Mvvm.ComponentModel;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Fila editable del formulario de compra. Vive solo en la UI — al confirmar,
/// PurchasesViewModel arma el PurchaseFormDto a partir de estas filas.
/// </summary>
public partial class PurchaseLineItem : ObservableObject
{
    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private string _quantityText = string.Empty;

    [ObservableProperty]
    private string _unitPriceText = string.Empty;

    public string UnitLabel => SelectedProduct?.UnitAbbreviation ?? string.Empty;

    partial void OnSelectedProductChanged(ProductStockDto? value) => OnPropertyChanged(nameof(UnitLabel));
}
