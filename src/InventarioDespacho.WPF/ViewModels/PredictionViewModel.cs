using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// "Predicción de agotamiento" (sección 15 del documento de arquitectura):
/// elige un producto consumible y un período de análisis (30 días por
/// defecto, configurable), y muestra la estimación de días restantes y fecha
/// de agotamiento, o el mensaje de datos insuficientes cuando corresponda.
/// </summary>
public partial class PredictionViewModel : ViewModelBase
{
    private readonly IPredictionService _predictionService;
    private readonly IStockQueryService _stockService;
    private bool _loaded;

    public ObservableCollection<ProductStockDto> Products { get; } = new();

    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private string _periodDaysText = "30";

    [ObservableProperty]
    private PredictionResultDto? _result;

    public PredictionViewModel(IPredictionService predictionService, IStockQueryService stockService)
    {
        _predictionService = predictionService;
        _stockService = stockService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        var products = await _stockService.GetOverviewAsync(searchText: null, categoryId: null);
        Products.Clear();
        foreach (var product in products.Where(p => p.ProductType == ProductType.Consumible))
        {
            Products.Add(product);
        }

        SelectedProduct = Products.FirstOrDefault();

        if (SelectedProduct is not null)
        {
            await PredictAsync();
        }

        _loaded = true;
    }

    [RelayCommand]
    private async Task PredictAsync()
    {
        ErrorMessage = null;
        Result = null;

        if (SelectedProduct is null)
        {
            ErrorMessage = Strings.Instance.ComparisonSelectProductError;
            return;
        }

        if (!int.TryParse(PeriodDaysText, out var periodDays) || periodDays < 1)
        {
            ErrorMessage = Strings.Instance.PredictionInvalidPeriodError;
            return;
        }

        IsBusy = true;
        try
        {
            var predictionResult = await _predictionService.PredictAsync(SelectedProduct.ProductId, periodDays);

            if (!predictionResult.IsSuccess)
            {
                ErrorMessage = predictionResult.Error;
                return;
            }

            Result = predictionResult.Value;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
