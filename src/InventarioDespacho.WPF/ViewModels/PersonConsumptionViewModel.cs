using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// "Consumo por persona" (sección 10 del documento de arquitectura): consumo
/// diario/semanal/mensual/anual de una persona, desglosado por producto, más un
/// gráfico comparativo entre todas las personas del período. La comparación usa
/// número de movimientos, no cantidad total — ver justificación en
/// PersonComparisonDto.
/// </summary>
public partial class PersonConsumptionViewModel : ViewModelBase
{
    private readonly IConsumptionReportService _reportService;
    private readonly IPersonService _personService;
    private bool _loaded;

    public ObservableCollection<PersonDto> People { get; } = new();
    public ObservableCollection<ProductConsumptionDto> ByProduct { get; } = new();
    public ObservableCollection<ISeries> ComparisonSeries { get; } = new();
    public ObservableCollection<string> ComparisonLabels { get; } = new();
    public ObservableCollection<LiveChartsCore.SkiaSharpView.Axis> ComparisonXAxes { get; } = new();

    [ObservableProperty]
    private PersonDto? _selectedPerson;

    [ObservableProperty]
    private DateTime _fromDate = DateTime.Today.AddDays(-6);

    [ObservableProperty]
    private DateTime _toDate = DateTime.Today;

    [ObservableProperty]
    private int _totalMovements;

    public PersonConsumptionViewModel(IConsumptionReportService reportService, IPersonService personService)
    {
        _reportService = reportService;
        _personService = personService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        var people = await _personService.GetActiveAsync();
        People.Clear();
        foreach (var person in people)
        {
            People.Add(person);
        }

        SelectedPerson = People.FirstOrDefault();

        if (SelectedPerson is not null)
        {
            await SearchAsync();
        }

        _loaded = true;
    }

    [RelayCommand]
    private void SetToday()
    {
        FromDate = DateTime.Today;
        ToDate = DateTime.Today;
    }

    [RelayCommand]
    private void SetThisWeek()
    {
        var diffToMonday = ((int)DateTime.Today.DayOfWeek + 6) % 7;
        FromDate = DateTime.Today.AddDays(-diffToMonday);
        ToDate = DateTime.Today;
    }

    [RelayCommand]
    private void SetThisMonth()
    {
        FromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ToDate = DateTime.Today;
    }

    [RelayCommand]
    private void SetThisYear()
    {
        FromDate = new DateTime(DateTime.Today.Year, 1, 1);
        ToDate = DateTime.Today;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (SelectedPerson is null)
        {
            ErrorMessage = "Debe seleccionar una persona.";
            return;
        }

        if (FromDate > ToDate)
        {
            ErrorMessage = "La fecha inicial no puede ser posterior a la fecha final.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            // El rango incluye el día completo hasta las 23:59:59.
            var to = ToDate.Date.AddDays(1).AddTicks(-1);

            var report = await _reportService.GetPersonReportAsync(SelectedPerson.Id, FromDate.Date, to);

            ByProduct.Clear();
            foreach (var product in report.ByProduct)
            {
                ByProduct.Add(product);
            }
            TotalMovements = report.TotalMovements;

            var comparison = await _reportService.GetComparisonAsync(FromDate.Date, to);
            UpdateComparisonChart(comparison);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateComparisonChart(IReadOnlyList<PersonComparisonDto> comparison)
    {
        ComparisonLabels.Clear();
        foreach (var entry in comparison)
        {
            ComparisonLabels.Add(entry.PersonName);
        }

        ComparisonXAxes.Clear();
        ComparisonXAxes.Add(new LiveChartsCore.SkiaSharpView.Axis
        {
            Labels = ComparisonLabels.ToArray(),
            LabelsRotation = comparison.Count > 4 ? 45 : 0
        });

        ComparisonSeries.Clear();
        ComparisonSeries.Add(new ColumnSeries<int>
        {
            Name = "Movimientos de consumo",
            Values = comparison.Select(c => c.MovementCount).ToArray()
        });
    }
}
