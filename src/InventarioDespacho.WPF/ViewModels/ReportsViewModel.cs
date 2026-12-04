using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Pantalla de Reportes (sección 18 del documento de arquitectura). No incluye
/// "Inventario actual" ni "Consumo por persona" — tienen pantalla propia con
/// mejor UX (Inventario, Fase 4; Consumo por persona, Fase 6). El resto de los
/// reportes de la sección 18 vive acá, con los filtros comunes de fecha,
/// categoría, producto y persona (más tipo de movimiento, solo para el
/// historial) aplicados según corresponda a cada reporte.
///
/// IMPORTANTE sobre Results: cada tipo de reporte usa un DTO distinto, y el
/// DataGrid de la vista genera sus columnas automáticamente (AutoGenerateColumns)
/// según el tipo de los objetos que recibe. WPF solo regenera esas columnas
/// cuando el ItemsSource CAMBIA DE REFERENCIA, no cuando la misma colección
/// simplemente se vacía y se vuelve a llenar — por eso Results se REEMPLAZA por
/// una colección nueva en cada ejecución (nunca Clear() + Add()), para que las
/// columnas siempre correspondan al reporte actualmente seleccionado.
/// </summary>
public partial class ReportsViewModel : ViewModelBase
{
    private readonly IReportService _reportService;
    private readonly ICategoryService _categoryService;
    private readonly IStockQueryService _stockService;
    private readonly IPersonService _personService;
    private bool _loaded;

    public record ReportOption(string Key, string Label)
    {
        public override string ToString() => Label;
    }

    public IReadOnlyList<ReportOption> ReportOptions { get; } = new List<ReportOption>
    {
        new("history", Strings.Instance.ReportOptionHistory),
        new("byCategory", Strings.Instance.ReportOptionByCategory),
        new("byProduct", Strings.Instance.ReportOptionByProduct),
        new("topProducts", Strings.Instance.ReportOptionTopProducts),
        new("evolution", Strings.Instance.ReportOptionEvolution),
        new("increases", Strings.Instance.ReportOptionIncreases),
        new("decreases", Strings.Instance.ReportOptionDecreases),
        new("nearDepletion", Strings.Instance.ReportOptionNearDepletion),
        new("purchases", Strings.Instance.ReportOptionPurchases),
        new("spend", Strings.Instance.ReportOptionSpend)
    };

    public ObservableCollection<CategoryDto> Categories { get; } = new();
    public ObservableCollection<ProductStockDto> Products { get; } = new();
    public ObservableCollection<PersonDto> People { get; } = new();

    [ObservableProperty]
    private ObservableCollection<object> _results = new();

    [ObservableProperty]
    private ReportOption _selectedReport;

    [ObservableProperty]
    private DateTime _fromDate = DateTime.Today.AddDays(-29);

    [ObservableProperty]
    private DateTime _toDate = DateTime.Today;

    [ObservableProperty]
    private CategoryDto? _selectedCategory;

    [ObservableProperty]
    private ProductStockDto? _selectedProduct;

    [ObservableProperty]
    private PersonDto? _selectedPerson;

    [ObservableProperty]
    private string _maxDaysRemainingText = "14";

    [ObservableProperty]
    private decimal? _totalSpend;

    public ReportsViewModel(
        IReportService reportService,
        ICategoryService categoryService,
        IStockQueryService stockService,
        IPersonService personService)
    {
        _reportService = reportService;
        _categoryService = categoryService;
        _stockService = stockService;
        _personService = personService;
        _selectedReport = ReportOptions[0];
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

        var products = await _stockService.GetOverviewAsync(searchText: null, categoryId: null);
        Products.Clear();
        foreach (var product in products)
        {
            Products.Add(product);
        }

        var people = await _personService.GetActiveAsync();
        People.Clear();
        foreach (var person in people)
        {
            People.Add(person);
        }

        _loaded = true;
        await RunAsync();
    }

    [RelayCommand]
    private async Task RunAsync()
    {
        if (FromDate > ToDate)
        {
            ErrorMessage = Strings.Instance.ReportsDateRangeError;
            return;
        }

        ErrorMessage = null;
        TotalSpend = null;
        IsBusy = true;
        try
        {
            var to = ToDate.Date.AddDays(1).AddTicks(-1);
            IReadOnlyList<object> rows;

            switch (SelectedReport.Key)
            {
                case "history":
                    rows = await _reportService.GetMovementHistoryAsync(
                        FromDate.Date, to, SelectedCategory?.Id, SelectedProduct?.ProductId, SelectedPerson?.Id, null);
                    break;

                case "byCategory":
                    rows = await _reportService.GetConsumptionByCategoryAsync(FromDate.Date, to);
                    break;

                case "byProduct":
                    rows = await _reportService.GetConsumptionByProductAsync(FromDate.Date, to);
                    break;

                case "topProducts":
                    rows = await _reportService.GetTopProductsAsync(FromDate.Date, to, top: 10);
                    break;

                case "evolution":
                    rows = await _reportService.GetConsumptionEvolutionAsync(FromDate.Date, to);
                    break;

                case "increases":
                    var increases = await _reportService.GetProductVariationsAsync(FromDate.Date, to);
                    rows = increases.Where(v => v.PercentageChange is > 0).Take(10).ToList();
                    break;

                case "decreases":
                    var decreases = await _reportService.GetProductVariationsAsync(FromDate.Date, to);
                    rows = decreases.Where(v => v.PercentageChange is < 0).OrderBy(v => v.PercentageChange).Take(10).ToList();
                    break;

                case "nearDepletion":
                    if (!int.TryParse(MaxDaysRemainingText, out var maxDays) || maxDays < 1)
                    {
                        ErrorMessage = Strings.Instance.ReportsInvalidThresholdError;
                        return;
                    }
                    rows = await _reportService.GetNearDepletionAsync(maxDays);
                    break;

                case "purchases":
                    rows = await _reportService.GetPurchasesAsync(FromDate.Date, to);
                    break;

                case "spend":
                    var spend = await _reportService.GetSpendSummaryAsync(FromDate.Date, to);
                    TotalSpend = spend.TotalAmount;
                    rows = spend.ByCategory.Cast<object>().ToList();
                    break;

                default:
                    rows = Array.Empty<object>();
                    break;
            }

            // Reemplazo de referencia (no Clear+Add) — ver comentario de clase.
            Results = new ObservableCollection<object>(rows);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
