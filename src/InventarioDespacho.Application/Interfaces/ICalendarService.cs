using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface ICalendarService
{
    /// <summary>Devuelve el mes completo (todos sus días, con o sin consumo) más las fechas de vencimiento registradas que caen dentro de ese mes.</summary>
    Task<CalendarMonthDto> GetMonthAsync(int year, int month, CancellationToken cancellationToken = default);
}
