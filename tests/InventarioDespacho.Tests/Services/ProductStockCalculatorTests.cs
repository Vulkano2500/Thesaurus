
using System.Linq;
using FluentAssertions;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Infrastructure.Repositories;
using InventarioDespacho.Tests.Common;
using Xunit;

namespace InventarioDespacho.Tests.Services;

public class ProductStockCalculatorTests : IntegrationTestBase
{
    private readonly ProductStockCalculator _calculator;

    public ProductStockCalculatorTests()
    {
        _calculator = new ProductStockCalculator(Context);
    }

    private Product SeedProduct(string sku)
    {
        var category = new Category
        {
            Name = $"Categoria de prueba {sku}"
        };

        var unit = Context.ProductUnits
            .SingleOrDefault(u => u.Name == "Unidad");

        if (unit is null)
        {
            unit = new ProductUnit
            {
                Name = "Unidad",
                Abbreviation = "u"
            };

            Context.ProductUnits.Add(unit);
        }

        var product = new Product
        {
            Sku = sku,
            Name = $"Producto {sku}",
            Category = category,
            BaseUnit = unit
        };

        Context.Categories.Add(category);
        Context.Products.Add(product);
        Context.SaveChanges();

        return product;
    }

    private void AddMovement(
        Product product,
        MovementType type,
        decimal quantity)
    {
        Context.InventoryMovements.Add(
            new InventoryMovement
            {
                ProductId = product.Id,
                MovementType = type,
                Quantity = quantity,
                UnitId = product.BaseUnitId
            });

        Context.SaveChanges();
    }

    [Fact]
    public async Task Producto_sin_movimientos_tiene_stock_cero()
    {
        var product = SeedProduct("SKU-001");

        var stock = await _calculator
            .GetCurrentStockAsync(product.Id);

        stock.Should().Be(0m);
    }

    [Theory]
    [InlineData(MovementType.Entrada, 10, 10)]
    [InlineData(MovementType.Devolucion, 5, 5)]
    [InlineData(MovementType.AjustePositivo, 3, 3)]
    [InlineData(MovementType.Consumo, 4, -4)]
    [InlineData(MovementType.Perdida, 2, -2)]
    [InlineData(MovementType.Descarte, 1, -1)]
    [InlineData(MovementType.AjusteNegativo, 6, -6)]
    public async Task Cada_tipo_de_movimiento_suma_con_el_signo_correcto(
        MovementType type,
        decimal quantity,
        decimal expectedStock)
    {
        var product = SeedProduct($"SKU-{type}");

        AddMovement(product, type, quantity);

        var stock = await _calculator
            .GetCurrentStockAsync(product.Id);

        stock.Should().Be(expectedStock);
    }

    [Fact]
    public async Task Combina_entradas_y_salidas_correctamente()
    {
        var product = SeedProduct("SKU-COMBO");

        AddMovement(product, MovementType.Entrada, 100);
        AddMovement(product, MovementType.Consumo, 30);
        AddMovement(product, MovementType.Perdida, 5);
        AddMovement(product, MovementType.Devolucion, 2);

        var stock = await _calculator
            .GetCurrentStockAsync(product.Id);

        stock.Should().Be(67m);
    }

    [Fact]
    public async Task El_calculo_en_lote_coincide_con_el_calculo_individual()
    {
        var productA = SeedProduct("SKU-BATCH-A");
        var productB = SeedProduct("SKU-BATCH-B");

        AddMovement(productA, MovementType.Entrada, 50);
        AddMovement(productA, MovementType.Consumo, 15);

        AddMovement(productB, MovementType.Entrada, 30);
        AddMovement(productB, MovementType.Perdida, 5);

        var individualA = await _calculator
            .GetCurrentStockAsync(productA.Id);

        var individualB = await _calculator
            .GetCurrentStockAsync(productB.Id);

        var batch = await _calculator
            .GetCurrentStockAsync(
                new[] { productA.Id, productB.Id });

        batch[productA.Id].Should().Be(individualA);
        batch[productB.Id].Should().Be(individualB);

        batch[productA.Id].Should().Be(35m);
        batch[productB.Id].Should().Be(25m);
    }

    [Fact]
    public async Task El_calculo_en_lote_devuelve_cero_para_productos_sin_movimientos()
    {
        var product = SeedProduct("SKU-EMPTY");

        var batch = await _calculator
            .GetCurrentStockAsync(new[] { product.Id });

        batch[product.Id].Should().Be(0m);
    }
}
