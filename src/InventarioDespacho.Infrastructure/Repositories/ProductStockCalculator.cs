using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

/// <summary>
/// Calcula el stock en tiempo real con un SUM condicional sobre InventoryMovement
/// (sección H del documento de arquitectura, decisión #4). Índice
/// (ProductId, MovementType) en la tabla para que esta consulta sea rápida.
/// </summary>
public class ProductStockCalculator : IProductStockCalculator
{
    private static readonly MovementType[] PositiveTypes =
    {
        MovementType.Entrada, MovementType.Devolucion, MovementType.AjustePositivo
    };

    private readonly AppDbContext _context;

    public ProductStockCalculator(AppDbContext context)
    {
        _context = context;
    }

    public async Task<decimal> GetCurrentStockAsync(int productId, CancellationToken cancellationToken = default)
    {
        var movements = await _context.InventoryMovements
            .Where(m => m.ProductId == productId)
            .Select(m => new { m.MovementType, m.Quantity })
            .ToListAsync(cancellationToken);

        return Sum(movements.Select(m => (m.MovementType, m.Quantity)));
    }

    public async Task<IReadOnlyDictionary<int, decimal>> GetCurrentStockAsync(
        IEnumerable<int> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToList();

        var movements = await _context.InventoryMovements
            .Where(m => ids.Contains(m.ProductId))
            .Select(m => new { m.ProductId, m.MovementType, m.Quantity })
            .ToListAsync(cancellationToken);

        var result = ids.ToDictionary(id => id, _ => 0m);

        foreach (var group in movements.GroupBy(m => m.ProductId))
        {
            result[group.Key] = Sum(group.Select(m => (m.MovementType, m.Quantity)));
        }

        return result;
    }

    private static decimal Sum(IEnumerable<(MovementType Type, decimal Quantity)> movements) =>
        movements.Sum(m => PositiveTypes.Contains(m.Type) ? m.Quantity : -m.Quantity);
}
