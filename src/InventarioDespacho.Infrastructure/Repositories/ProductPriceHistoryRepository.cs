using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;

namespace InventarioDespacho.Infrastructure.Repositories;

public class ProductPriceHistoryRepository : GenericRepository<ProductPriceHistory>, IProductPriceHistoryRepository
{
    public ProductPriceHistoryRepository(AppDbContext context) : base(context)
    {
    }
}
