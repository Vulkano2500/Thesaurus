using InventarioDespacho.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventarioDespacho.Infrastructure.Data;

/// <summary>
/// Contexto de EF Core sobre inventario.db. No contiene lógica de negocio — solo
/// mapeo de entidades a tablas (delegado a las clases IEntityTypeConfiguration
/// en Data/Configurations) y el registro de DbSets.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<AssetUnit> AssetUnits => Set<AssetUnit>();
    public DbSet<AssetUnitPhoto> AssetUnitPhotos => Set<AssetUnitPhoto>();
    public DbSet<AssetAssignmentLog> AssetAssignmentLogs => Set<AssetAssignmentLog>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<ProductPriceHistory> ProductPriceHistories => Set<ProductPriceHistory>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseLine> PurchaseLines => Set<PurchaseLine>();
    public DbSet<AlertLog> AlertLogs => Set<AlertLog>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<SupplyRequest> SupplyRequests => Set<SupplyRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las clases IEntityTypeConfiguration<T> definidas en este
        // ensamblado (una por entidad, en Data/Configurations) en vez de configurar
        // el modelo aquí mismo — mantiene este archivo corto y cada mapeo junto a
        // su propia documentación.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
