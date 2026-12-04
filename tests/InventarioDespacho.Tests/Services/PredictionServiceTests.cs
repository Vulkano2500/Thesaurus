using FluentAssertions;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para PredictionService: menos de 3 días
/// distintos con consumo → datos insuficientes; el promedio se calcula sobre el
/// largo total del período; EstimatedDaysRemaining nunca es negativo; un
/// producto Reutilizable siempre falla con el mensaje de la sección 7.
/// </summary>
public class PredictionServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly Mock<IProductStockCalculator> _stockCalculator = new();
    private readonly PredictionService _service;

    public PredictionServiceTests()
    {
        _service = new PredictionService(_products.Object, _movements.Object, _stockCalculator.Object);
    }

    private Product SetupProduct(int id = 1, ProductType type = ProductType.Consumible, string name = "Papel A4")
    {
        var product = new Product
        {
            Id = id,
            Sku = "SKU-1",
            Name = name,
            ProductType = type,
            Category = new Category { Name = "Papelería" },
            BaseUnit = new ProductUnit { Name = "Resma", Abbreviation = "res" }
        };

        _products.Setup(p => p.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        return product;
    }

    private void SetupMovements(IReadOnlyList<InventoryMovement> movements)
    {
        _movements.Setup(m => m.GetConsumptionByProductAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(movements);
    }

    private static InventoryMovement Movement(DateTime date, decimal quantity) => new()
    {
        MovementType = MovementType.Consumo,
        Date = date,
        Quantity = quantity
    };

    [Fact]
    public async Task Producto_reutilizable_siempre_falla_con_el_mensaje_de_la_seccion_7()
    {
        SetupProduct(type: ProductType.Reutilizable, name: "Taladro");

        var result = await _service.PredictAsync(1);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("reutilizable");
    }

    [Fact]
    public async Task Menos_de_tres_dias_distintos_con_consumo_da_datos_insuficientes()
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        // Solo 2 días distintos, aunque haya varios movimientos.
        SetupMovements(new[]
        {
            Movement(DateTime.Today.AddDays(-1), 5m),
            Movement(DateTime.Today.AddDays(-1), 3m),
            Movement(DateTime.Today, 4m)
        });

        var result = await _service.PredictAsync(1, periodDays: 30);

        result.IsSuccess.Should().BeTrue();
        result.Value.HasSufficientData.Should().BeFalse();
        result.Value.AverageDailyConsumption.Should().BeNull();
        result.Value.EstimatedDaysRemaining.Should().BeNull();
        result.Value.EstimatedDepletionDate.Should().BeNull();
        result.Value.Trend.Should().BeNull();
    }

    [Fact]
    public async Task Sin_consumo_total_da_datos_insuficientes_aunque_haya_dias_distintos()
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        SetupMovements(Array.Empty<InventoryMovement>());

        var result = await _service.PredictAsync(1, periodDays: 30);

        result.Value.HasSufficientData.Should().BeFalse();
    }

    [Fact]
    public async Task El_promedio_diario_se_calcula_sobre_el_largo_total_del_periodo()
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        // 30 unidades consumidas en 3 días distintos, dentro de un período de 30 días:
        // el promedio debe ser 30/30 = 1, NO 30/3 = 10.
        SetupMovements(new[]
        {
            Movement(DateTime.Today.AddDays(-2), 10m),
            Movement(DateTime.Today.AddDays(-1), 10m),
            Movement(DateTime.Today, 10m)
        });

        var result = await _service.PredictAsync(1, periodDays: 30);

        result.Value.HasSufficientData.Should().BeTrue();
        result.Value.AverageDailyConsumption.Should().Be(1m);
    }

    [Fact]
    public async Task EstimatedDaysRemaining_nunca_es_negativo_aunque_el_stock_ya_este_agotado()
    {
        SetupProduct();
        // Stock ya en 0 (o negativo por algún ajuste manual) con consumo activo.
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(0m);

        SetupMovements(new[]
        {
            Movement(DateTime.Today.AddDays(-2), 5m),
            Movement(DateTime.Today.AddDays(-1), 5m),
            Movement(DateTime.Today, 5m)
        });

        var result = await _service.PredictAsync(1, periodDays: 30);

        result.Value.EstimatedDaysRemaining.Should().NotBeNull();
        result.Value.EstimatedDaysRemaining!.Value.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task Periodo_invalido_devuelve_fallo_sin_consultar_repositorios()
    {
        var result = await _service.PredictAsync(1, periodDays: 0);

        result.IsSuccess.Should().BeFalse();
        _products.Verify(p => p.GetByIdWithDetailsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
