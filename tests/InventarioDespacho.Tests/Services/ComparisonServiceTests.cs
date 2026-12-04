using FluentAssertions;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para ComparisonService: fórmula exacta
/// de variación %, y los dos casos borde de división por cero (sin repetir el
/// mismo mensaje para ambos, porque significan cosas distintas para el usuario).
/// </summary>
public class ComparisonServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly ComparisonService _service;

    public ComparisonServiceTests()
    {
        _service = new ComparisonService(_products.Object, _movements.Object);
    }

    private void SetupProduct(int id = 1, string name = "Papel A4")
    {
        var product = new Product
        {
            Id = id,
            Sku = "SKU-1",
            Name = name,
            Category = new Category { Name = "Papelería" },
            BaseUnit = new ProductUnit { Name = "Resma", Abbreviation = "res" }
        };

        _products.Setup(p => p.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
    }

    private void SetupConsumption(decimal current, decimal previous)
    {
        // El servicio llama primero al período actual y luego al anterior.
        _movements.SetupSequence(m => m.GetConsumptionQuantityAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(current)
            .ReturnsAsync(previous);
    }

    [Fact]
    public async Task Producto_inexistente_devuelve_fallo()
    {
        _products.Setup(p => p.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var result = await _service.CompareAsync(99, ComparisonPeriod.Week);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("El producto seleccionado ya no existe.");
    }

    [Theory]
    [InlineData(150, 100, 50)]   // Aumento del 50%
    [InlineData(50, 100, -50)]   // Disminución del 50%
    [InlineData(100, 100, 0)]    // Sin cambio
    public async Task Calcula_la_variacion_porcentual_con_la_formula_exacta(decimal current, decimal previous, decimal expectedPercentage)
    {
        SetupProduct();
        SetupConsumption(current, previous);

        var result = await _service.CompareAsync(1, ComparisonPeriod.Week);

        result.IsSuccess.Should().BeTrue();
        result.Value.PercentageChange.Should().Be(expectedPercentage);
    }

    [Theory]
    [InlineData(150, "Aumento")]
    [InlineData(50, "Disminución")]
    public async Task Clasifica_la_tendencia_segun_el_signo_de_la_variacion(decimal current, string expectedTrend)
    {
        SetupProduct();
        SetupConsumption(current, 100);

        var result = await _service.CompareAsync(1, ComparisonPeriod.Month);

        result.Value.Trend.Should().Be(expectedTrend);
    }

    [Fact]
    public async Task Anterior_cero_y_actual_cero_es_sin_variacion_sin_porcentaje()
    {
        SetupProduct();
        SetupConsumption(current: 0, previous: 0);

        var result = await _service.CompareAsync(1, ComparisonPeriod.Day);

        result.Value.PercentageChange.Should().BeNull();
        result.Value.Trend.Should().Be("Sin variación");
    }

    [Fact]
    public async Task Anterior_cero_y_actual_mayor_a_cero_es_sin_historial_suficiente_sin_dividir_por_cero()
    {
        SetupProduct();
        SetupConsumption(current: 20, previous: 0);

        var result = await _service.CompareAsync(1, ComparisonPeriod.Day);

        result.Value.PercentageChange.Should().BeNull();
        result.Value.Trend.Should().Be("Sin historial suficiente para calcular variación");
    }
}
