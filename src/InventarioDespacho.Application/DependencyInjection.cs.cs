using FluentValidation;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace InventarioDespacho.Application;

/// <summary>
/// Punto único de registro de los Services y Validators de Application.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining(typeof(DependencyInjection));

        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductUnitService, ProductUnitService>();
        services.AddScoped<IInventoryMovementService, InventoryMovementService>();
        services.AddScoped<IStockQueryService, StockQueryService>();
        services.AddScoped<IConsumptionService, ConsumptionService>();
        services.AddScoped<IPersonService, PersonService>();
        services.AddScoped<IConsumptionReportService, ConsumptionReportService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IComparisonService, ComparisonService>();
        services.AddScoped<IPredictionService, PredictionService>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<AlertEvaluationService>();
        services.AddScoped<ISupplyRequestService, SupplyRequestService>();
        services.AddScoped<IAssetUnitService, AssetUnitService>();
        services.AddScoped<ISettingsService, SettingsService>();

        // Singleton deliberado: ver comentario en ISupplyRequestNotifier — el
        // evento en memoria debe ser el mismo objeto para todo el proceso,
        // compartido entre el scope de escritorio y cualquier circuito Blazor
        // del portal, sin importar quién lo dispara ni quién escucha.
        services.AddSingleton<ISupplyRequestNotifier, SupplyRequestNotifier>();

        return services;
    }
}
