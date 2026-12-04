using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Calendario de consumo (sección 17 del documento de arquitectura). Muestra una
/// grilla mensual de 42 celdas (6 semanas x 7 días, con relleno de días de meses
/// adyacentes) y, al seleccionar un día, el detalle por categoría y por producto.
/// </summary>
public partial class CalendarViewModel : ViewModelBase
{
    private readonly ICalendarService _calendarService;
    private bool _loaded;

    public ObservableCollection<CalendarDayCell> Days { get; } = new();

    [ObservableProperty]
    private int _year;

    [ObservableProperty]
    private int _month;

    [ObservableProperty]
    private string _monthLabel = string.Empty;

    [ObservableProperty]
    private CalendarDayCell? _selectedDay;

    public CalendarViewModel(ICalendarService calendarService)
    {
        _calendarService = calendarService;
        Year = DateTime.Today.Year;
        Month = DateTime.Today.Month;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadMonthAsync();
        _loaded = true;
    }

    [RelayCommand]
    private async Task PreviousMonthAsync()
    {
        var previous = new DateTime(Year, Month, 1).AddMonths(-1);
        Year = previous.Year;
        Month = previous.Month;
        await LoadMonthAsync();
    }

    [RelayCommand]
    private async Task NextMonthAsync()
    {
        var next = new DateTime(Year, Month, 1).AddMonths(1);
        Year = next.Year;
        Month = next.Month;
        await LoadMonthAsync();
    }

    [RelayCommand]
    private void SelectDay(CalendarDayCell? cell)
    {
        if (cell?.Day is null)
        {
            return; // Las celdas de relleno (fuera del mes) no tienen detalle.
        }

        if (SelectedDay is not null)
        {
            SelectedDay.IsSelected = false;
        }

        SelectedDay = cell;
        cell.IsSelected = true;
    }

    private async Task LoadMonthAsync()
    {
        IsBusy = true;
        try
        {
            var monthDto = await _calendarService.GetMonthAsync(Year, Month);

            // Cultura según el idioma activo (no fija en "es-ES"): así "agosto
            // 2026" pasa a "agosto de 2026" (formato de pt-BR) al cambiar el
            // idioma, en vez de quedar siempre en español.
            var cultureCode = Strings.Instance.CurrentLanguage == "pt-BR" ? "pt-BR" : "es-ES";
            MonthLabel = new DateTime(Year, Month, 1).ToString("MMMM yyyy", CultureInfo.GetCultureInfo(cultureCode));

            var firstDayOfMonth = new DateTime(Year, Month, 1);

            // La grilla empieza en el lunes on/antes del 1° del mes (semana
            // completa, lunes a domingo) y siempre tiene 42 celdas (6 semanas),
            // para que la altura de la grilla no salte entre meses.
            var offset = ((int)firstDayOfMonth.DayOfWeek + 6) % 7;
            var gridStart = firstDayOfMonth.AddDays(-offset);

            var dayByDate = monthDto.Days.ToDictionary(d => d.Date);

            Days.Clear();
            for (var i = 0; i < 42; i++)
            {
                var date = gridStart.AddDays(i);
                var isCurrentMonth = date.Month == Month && date.Year == Year;
                dayByDate.TryGetValue(date, out var dayDto);

                Days.Add(new CalendarDayCell(date, isCurrentMonth, isCurrentMonth ? dayDto : null));
            }

            // Selecciona hoy por defecto si cae dentro del mes mostrado; si no, el
            // primer día del mes con algo de detalle disponible.
            var todayCell = Days.FirstOrDefault(d => d.IsCurrentMonth && d.Date == DateTime.Today);
            SelectDay(todayCell ?? Days.FirstOrDefault(d => d.IsCurrentMonth));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
