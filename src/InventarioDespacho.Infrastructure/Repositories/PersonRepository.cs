using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Repositories;

public class PersonRepository : GenericRepository<Person>, IPersonRepository
{
    public PersonRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Person>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Where(p => p.IsActive).OrderBy(p => p.FirstName).ThenBy(p => p.LastName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Person>> GetAllOrderedAsync(CancellationToken cancellationToken = default) =>
        await DbSet.OrderBy(p => p.FirstName).ThenBy(p => p.LastName).ToListAsync(cancellationToken);
}
