using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Interfaces;
using InventarioDespacho.Infrastructure.Data;
using InventarioDespacho.Infrastructure.Repositories;
using InventarioDespacho.Infrastructure.Services;
using InventarioDespacho.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventarioDespacho.Infrastructure;

/// <summary>
/// Punto único de registro de todos los servicios que aporta la capa Infrastructure.
/// La capa WPF llama a <see cref="AddInfrastructure"/> una sola vez, en el arranque,
/// y no necesita conocer los detalles de qué implementación concreta hay detrás de
/// cada interfaz de Domain/Application.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(DatabasePathProvider.ConnectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductUnitRepository, ProductUnitRepository>();
        services.AddScoped<IInventoryMovementRepository, InventoryMovementRepository>();
        services.AddScoped<IAlertLogRepository, AlertLogRepository>();
        services.AddScoped<IProductStockCalculator, ProductStockCalculator>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IProductPriceHistoryRepository, ProductPriceHistoryRepository>();
        services.AddScoped<ISupplyRequestRepository, SupplyRequestRepository>();
        services.AddScoped<IAssetUnitRepository, AssetUnitRepository>();
        services.AddScoped<IAppSettingRepository, AppSettingRepository>();
        services.AddSingleton<IAssetPhotoStorage, AssetPhotoStorage>();

        // Fase 13: backups y restauración (implementación en Infrastructure porque
        // toca archivos y conexiones SQLite directamente, ver comentario en IBackupService).
        services.AddScoped<IBackupService, BackupService>();

        return services;
    }
}
