using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Dashboard (sección 13 del documento de arquitectura): tarjetas estadísticas
/// más cuatro gráficos generales. "Productos próximos a agotarse" no se incluye
/// todavía porque requiere el motor de predicción de la Fase 10.
/// </summary>
public partial class DashboardViewModel : ViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private bool _loaded;

    [ObservableProperty]
    private DashboardSummaryDto? _summary;

    public ObservableCollection<ISeries> CategorySeries { get; } = new();
    public ObservableCollection<Axis> CategoryXAxes { get; } = new();

    public ObservableCollection<ISeries> DailySeries { get; } = new();
    public ObservableCollection<Axis> DailyXAxes { get; } = new();

    public ObservableCollection<ISeries> TopProductsSeries { get; } = new();
    public ObservableCollection<Axis> TopProductsXAxes { get; } = new();

    public ObservableCollection<ISeries> MonthlySeries { get; } = new();
    public ObservableCollection<Axis> MonthlyXAxes { get; } = new();

    public DashboardViewModel(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task EnsureLoadedAsync()
    {
        await RefreshAsync();
        _loaded = true;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        try
        {
            Summary = await _dashboardService.GetSummaryAsync();

            var byCategory = await _dashboardService.GetConsumptionByCategoryAsync();
            SetChart(CategorySeries, CategoryXAxes, byCategory.Select(c => c.CategoryName), byCategory.Select(c => c.MovementCount));

            var daily = await _dashboardService.GetDailyConsumptionAsync();
            SetChart(DailySeries, DailyXAxes, daily.Select(d => d.Date.ToString("dd/MM")), daily.Select(d => d.MovementCount));

            var topProducts = await _dashboardService.GetTopProductsAsync();
            SetChart(TopProductsSeries, TopProductsXAxes, topProducts.Select(p => p.ProductName), topProducts.Select(p => p.MovementCount));

            var monthly = await _dashboardService.GetMonthlyEvolutionAsync();
            SetChart(MonthlySeries, MonthlyXAxes, monthly.Select(m => m.MonthLabel), monthly.Select(m => m.MovementCount));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void SetChart(
        ObservableCollection<ISeries> series,
        ObservableCollection<Axis> xAxes,
        IEnumerable<string> labels,
        IEnumerable<int> values)
    {
        var labelList = labels.ToArray();

        series.Clear();
        series.Add(new ColumnSeries<int>
        {
            Name = "Movimientos de consumo",
            Values = values.ToArray()
        });

        xAxes.Clear();
        xAxes.Add(new Axis
        {
            Labels = labelList,
            LabelsRotation = labelList.Length > 6 ? 45 : 0
        });
    }
}
