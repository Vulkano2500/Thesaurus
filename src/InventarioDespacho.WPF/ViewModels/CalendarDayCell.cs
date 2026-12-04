using CommunityToolkit.Mvvm.ComponentModel;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Una celda de la grilla del calendario (6 semanas x 7 días = 42 celdas). Las
/// celdas de días fuera del mes mostrado (relleno inicial/final de la grilla)
/// tienen <see cref="Day"/> = null y no son seleccionables.
/// </summary>
public partial class CalendarDayCell : ObservableObject
{
    public DateTime Date { get; }
    public bool IsCurrentMonth { get; }
    public CalendarDayDto? Day { get; }

    [ObservableProperty]
    private bool _isSelected;

    public CalendarDayCell(DateTime date, bool isCurrentMonth, CalendarDayDto? day)
    {
        Date = date;
        IsCurrentMonth = isCurrentMonth;
        Day = day;
    }
}
