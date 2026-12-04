using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// "Comparación de consumo" (sección 14 del documento de arquitectura): elige un
/// producto y un período, y muestra la variación % contra el período anterior
/// equivalente. Reutiliza el mismo enum ComparisonPeriod que expone Application.
/// </summary>
public partial class ComparisonViewModel : ViewModelBase
{
    private readonly IComparisonService _comparisonService;
    private readonly IStockQueryService _stockService;
    private bool _loaded;

    public ObservableCollection<ProductStockDto> Products { get; } = new();

    // Método (no una lista fija) para que tome el idioma ACTUAL al construir
    // el ViewModel — ver el mismo comentario en NewMovementWindow.xaml.cs.
    public IReadOnlyList<PeriodOption> PeriodOptions { get; } = new List<PeriodOption>
    {
        new(ComparisonPeriod.Day, Strings.Instance.ComparisonPeriodDay),
        new(ComparisonPeriod.Week, Strings.Instance.ComparisonPeriodWeek),
        new(ComparisonPeriod.Month, Strings.Instance.ComparisonPeriodMonth),
        new(ComparisonPeriod.Year, Strings.Instance.ComparisonPeriodYear)
    };

    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private PeriodOption _selectedPeriod;

    [ObservableProperty]
    private PeriodComparisonDto? _result;

    public ComparisonViewModel(IComparisonService comparisonService, IStockQueryService stockService)
    {
        _comparisonService = comparisonService;
        _stockService = stockService;
        _selectedPeriod = PeriodOptions[0];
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
            await CompareAsync();
        }

        _loaded = true;
    }

    [RelayCommand]
    private async Task CompareAsync()
    {
        if (SelectedProduct is null)
        {
            ErrorMessage = Strings.Instance.ComparisonSelectProductError;
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var comparisonResult = await _comparisonService.CompareAsync(SelectedProduct.ProductId, SelectedPeriod.Value);

            if (!comparisonResult.IsSuccess)
            {
                ErrorMessage = comparisonResult.Error;
                Result = null;
                return;
            }

            Result = comparisonResult.Value;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public record PeriodOption(ComparisonPeriod Value, string Label)
    {
        public override string ToString() => Label;
    }
}
