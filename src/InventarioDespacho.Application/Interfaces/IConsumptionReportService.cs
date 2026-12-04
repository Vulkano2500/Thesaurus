using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IConsumptionReportService
{
    /// <summary>Consumo de una persona en el rango [from, to], agrupado por producto.</summary>
    Task<PersonConsumptionReportDto> GetPersonReportAsync(int personId, DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Comparativa entre todas las personas activas, por número de movimientos de consumo en el rango.</summary>
    Task<IReadOnlyList<PersonComparisonDto>> GetComparisonAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
