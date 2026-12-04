using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

public interface IComparisonService
{
    Task<Result<PeriodComparisonDto>> CompareAsync(int productId, ComparisonPeriod period, CancellationToken cancellationToken = default);
}
