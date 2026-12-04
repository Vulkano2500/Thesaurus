using CommunityToolkit.Mvvm.ComponentModel;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Fila editable del formulario de consumo multi-producto. Vive solo en la UI —
/// no tiene equivalente en Application; al confirmar, ConsumptionViewModel arma
/// el ConsumptionFormDto a partir de estas filas.
/// </summary>
public partial class ConsumptionLineItem : ObservableObject
{
    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private string _quantityText = string.Empty;

    public string UnitLabel => SelectedProduct is null ? string.Empty : SelectedProduct.UnitAbbreviation;

    // Nota de alcance: a diferencia del menú/Configuración, esta propiedad no
    // se refresca sola si cambiás el idioma con la fila ya cargada — se
    // recalcula recién la próxima vez que cambia SelectedProduct. Aceptable
    // por ahora (ver el alcance de traducción en Strings.cs); channel de
    // refresco más fino queda para una fase posterior si hace falta.
    public string AvailableStockLabel => SelectedProduct is null
        ? string.Empty
        : $"{Strings.Instance.ConsumptionAvailablePrefix}{SelectedProduct.CurrentStock:0.############################} {SelectedProduct.UnitAbbreviation}";

    partial void OnSelectedProductChanged(ProductStockDto? value)
    {
        OnPropertyChanged(nameof(UnitLabel));
        OnPropertyChanged(nameof(AvailableStockLabel));
    }
}
