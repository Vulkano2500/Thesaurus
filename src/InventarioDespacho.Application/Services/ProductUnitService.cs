using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class ProductUnitService : IProductUnitService
{
    private readonly IProductUnitRepository _units;

    public ProductUnitService(IProductUnitRepository units)
    {
        _units = units;
    }

    public async Task<IReadOnlyList<ProductUnitDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var units = await _units.GetActiveAsync(cancellationToken);
        return units.Select(u => new ProductUnitDto(u.Id, u.Name, u.Abbreviation)).ToList();
    }
}
