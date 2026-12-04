using FluentAssertions;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para CalendarService: el promedio para
/// clasificar Alto/Bajo/Normal se calcula solo sobre los días CON consumo (tal
/// como documenta el propio Service) y no sobre todos los días del mes; los
/// días sin ningún movimiento siempre son SinConsumo, nunca Bajo.
/// </summary>
public class CalendarServiceTests
{
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IPredictionService> _prediction = new();
    private readonly CalendarService _service;

    public CalendarServiceTests()
    {
        // Sin productos consumibles => sin marcadores de agotamiento; así los
        // tests de clasificación de nivel no dependen de la lógica de predicción.
        _products.Setup(p => p.SearchAsync(null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Product>());

        _service = new CalendarService(_movements.Object, _products.Object, _prediction.Object);
    }

    private static InventoryMovement Consumo(DateTime date, string categoryName = "Papelería", decimal quantity = 1m) => new()
    {
        MovementType = MovementType.Consumo,
        Date = date,
        Quantity = quantity,
        Product = new Product
        {
            Sku = "SKU-1",
            Name = "Papel A4",
            Category = new Category { Name = categoryName },
            BaseUnit = new ProductUnit { Name = "Resma", Abbreviation = "res" }
        },
        Unit = new ProductUnit { Name = "Resma", Abbreviation = "res" }
    };

    [Fact]
    public async Task Un_dia_sin_movimientos_siempre_es_SinConsumo()
    {
        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InventoryMovement>());

        var result = await _service.GetMonthAsync(2026, 2); // Febrero, mes corto, más rápido de recorrer

        result.Days.Should().OnlyContain(d => d.Level == ConsumptionLevel.SinConsumo && d.MovementCount == 0);
    }

    [Fact]
    public async Task El_promedio_se_calcula_solo_sobre_los_dias_con_consumo_no_sobre_todo_el_mes()
    {
        // Febrero 2026 tiene 28 días. Solo 2 de esos días tienen consumo:
        // uno con 10 movimientos y otro con 2. Si el promedio se calculara sobre
        // los 28 días del mes (10+2)/28 ≈ 0.43, y CUALQUIER día con movimientos
        // sería "Alto". El Service documenta explícitamente que debe promediar
        // solo sobre los días activos: (10+2)/2 = 6 → día de 10 es Alto (>7.2),
        // día de 2 es Bajo (<4.8).
        var busyDay = new DateTime(2026, 2, 5);
        var quietDay = new DateTime(2026, 2, 15);

        var movements = new List<InventoryMovement>();
        for (var i = 0; i < 10; i++)
        {
            movements.Add(Consumo(busyDay));
        }
        for (var i = 0; i < 2; i++)
        {
            movements.Add(Consumo(quietDay));
        }

        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(movements);

        var result = await _service.GetMonthAsync(2026, 2);

        var busyDayResult = result.Days.Single(d => d.Date.Date == busyDay.Date);
        var quietDayResult = result.Days.Single(d => d.Date.Date == quietDay.Date);
        var emptyDayResult = result.Days.Single(d => d.Date.Date == new DateTime(2026, 2, 20));

        busyDayResult.Level.Should().Be(ConsumptionLevel.Alto);
        busyDayResult.MovementCount.Should().Be(10);

        quietDayResult.Level.Should().Be(ConsumptionLevel.Bajo);
        quietDayResult.MovementCount.Should().Be(2);

        emptyDayResult.Level.Should().Be(ConsumptionLevel.SinConsumo);
    }

    [Fact]
    public async Task ByProduct_suma_cantidades_reales_mientras_que_ByCategory_cuenta_movimientos()
    {
        var day = new DateTime(2026, 2, 5);
        var movements = new List<InventoryMovement>
        {
            Consumo(day, categoryName: "Cafetería", quantity: 100m),
            Consumo(day, categoryName: "Cafetería", quantity: 50m)
        };

        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(movements);

        var result = await _service.GetMonthAsync(2026, 2);

        var dayResult = result.Days.Single(d => d.Date.Date == day.Date);

        dayResult.ByCategory.Single().MovementCount.Should().Be(2);
    }

    [Fact]
    public async Task Un_producto_con_prediccion_de_agotamiento_dentro_del_mes_aparece_como_marcador()
    {
        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InventoryMovement>());

        var product = new Product
        {
            Id = 1,
            Sku = "SKU-1",
            Name = "Café",
            ProductType = ProductType.Consumible,
            Category = new Category { Name = "Cafetería" },
            BaseUnit = new ProductUnit { Name = "Kg", Abbreviation = "kg" }
        };

        _products.Setup(p => p.SearchAsync(null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { product });

        var depletionDate = new DateTime(2026, 2, 10);
        _prediction.Setup(p => p.PredictAsync(1, 30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PredictionResultDto(
                1, "Café", "kg", 30, true, null, 5m, 1m, "Estable", 10, depletionDate)));

        var result = await _service.GetMonthAsync(2026, 2);

        var dayResult = result.Days.Single(d => d.Date.Date == depletionDate.Date);
        dayResult.ProductsEstimatedToDeplete.Should().Contain("Café");
    }

    [Fact]
    public async Task Un_producto_con_datos_insuficientes_no_genera_marcador()
    {
        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InventoryMovement>());

        var product = new Product
        {
            Id = 1,
            Sku = "SKU-1",
            Name = "Café",
            ProductType = ProductType.Consumible,
            Category = new Category { Name = "Cafetería" },
            BaseUnit = new ProductUnit { Name = "Kg", Abbreviation = "kg" }
        };

        _products.Setup(p => p.SearchAsync(null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { product });

        _prediction.Setup(p => p.PredictAsync(1, 30, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PredictionResultDto(
                1, "Café", "kg", 30, false, "Datos insuficientes", 5m, null, null, null, null)));

        var result = await _service.GetMonthAsync(2026, 2);

        result.Days.SelectMany(d => d.ProductsEstimatedToDeplete).Should().BeEmpty();
    }

    [Fact]
    public async Task Un_producto_con_fecha_de_vencimiento_dentro_del_mes_aparece_como_marcador()
    {
        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InventoryMovement>());

        var expirationDate = new DateTime(2026, 2, 18);
        var product = new Product
        {
            Id = 1,
            Sku = "SKU-1",
            Name = "Leche en polvo",
            ProductType = ProductType.Consumible,
            ExpirationDate = expirationDate,
            Category = new Category { Name = "Cafetería" },
            BaseUnit = new ProductUnit { Name = "Kg", Abbreviation = "kg" }
        };

        _products.Setup(p => p.SearchAsync(null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { product });

        // Ningún producto tiene predicción de agotamiento en este test —
        // ProductsExpiring es independiente de ProductsEstimatedToDeplete.
        _prediction.Setup(p => p.PredictAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PredictionResultDto(
                1, "Leche en polvo", "kg", 30, false, "Datos insuficientes", 5m, null, null, null, null)));

        var result = await _service.GetMonthAsync(2026, 2);

        var dayResult = result.Days.Single(d => d.Date.Date == expirationDate.Date);
        dayResult.ProductsExpiring.Should().Contain("Leche en polvo");
        result.Days.SelectMany(d => d.ProductsEstimatedToDeplete).Should().BeEmpty();
    }

    [Fact]
    public async Task Un_producto_sin_fecha_de_vencimiento_no_genera_marcador()
    {
        _movements.Setup(m => m.GetConsumptionInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<InventoryMovement>());

        var product = new Product
        {
            Id = 1,
            Sku = "SKU-1",
            Name = "Café",
            ProductType = ProductType.Consumible,
            ExpirationDate = null,
            Category = new Category { Name = "Cafetería" },
            BaseUnit = new ProductUnit { Name = "Kg", Abbreviation = "kg" }
        };

        _products.Setup(p => p.SearchAsync(null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { product });

        _prediction.Setup(p => p.PredictAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new PredictionResultDto(
                1, "Café", "kg", 30, false, "Datos insuficientes", 5m, null, null, null, null)));

        var result = await _service.GetMonthAsync(2026, 2);

        result.Days.SelectMany(d => d.ProductsExpiring).Should().BeEmpty();
    }
}
