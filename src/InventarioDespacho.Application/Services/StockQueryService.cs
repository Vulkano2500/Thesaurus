using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class StockQueryService : IStockQueryService
{
    private readonly IProductRepository _products;
    private readonly IProductStockCalculator _stockCalculator;

    public StockQueryService(IProductRepository products, IProductStockCalculator stockCalculator)
    {
        _products = products;
        _stockCalculator = stockCalculator;
    }

    public async Task<IReadOnlyList<ProductStockDto>> GetOverviewAsync(
        string? searchText, int? categoryId, CancellationToken cancellationToken = default)
    {
        var products = await _products.SearchAsync(searchText, categoryId, includeInactive: false, cancellationToken);
        var stockByProduct = await _stockCalculator.GetCurrentStockAsync(products.Select(p => p.Id), cancellationToken);

        return products.Select(p =>
        {
            var currentStock = stockByProduct.GetValueOrDefault(p.Id, 0m);
            var status = currentStock <= 0
                ? StockStatus.Agotado
                : currentStock <= p.MinStock
                    ? StockStatus.Bajo
                    : StockStatus.Normal;

            return new ProductStockDto(
                p.Id,
                p.Sku,
                p.Name,
                p.Category.Name,
                p.BaseUnit.Abbreviation,
                p.ProductType,
                currentStock,
                p.MinStock,
                p.RecommendedStock,
                p.MaxStock,
                status,
                p.PresentationSize,
                p.PresentationUnit?.Abbreviation);
        }).ToList();
    }
}
