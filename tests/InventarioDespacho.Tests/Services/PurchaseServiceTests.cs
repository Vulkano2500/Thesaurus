using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para PurchaseService: cada línea genera
/// un InventoryMovement de tipo Entrada con PurchaseLineId seteado; el precio
/// del producto y su historial se actualizan; si falla la validación de una
/// línea, no se crea la compra ni ningún movimiento.
/// </summary>
public class PurchaseServiceTests
{
    private readonly Mock<IPurchaseRepository> _purchases = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly Mock<IProductPriceHistoryRepository> _priceHistory = new();
    private readonly Mock<ISupplierRepository> _suppliers = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<PurchaseFormDto>> _validator = new();
    private readonly PurchaseService _service;

    public PurchaseServiceTests()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<PurchaseFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        // ExecuteInTransactionAsync en el mock debe realmente invocar el delegate
        // recibido, o la compra nunca se guardaría en las aserciones del test.
        _unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((operation, ct) => operation(ct));

        // Simula que AddAsync asigna un Id, como haría EF Core al hacer SaveChanges.
        var nextPurchaseId = 1;
        _purchases.Setup(p => p.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()))
            .Callback<Purchase, CancellationToken>((purchase, _) =>
            {
                purchase.Id = nextPurchaseId++;
                var lineId = 1;
                foreach (var line in purchase.Lines)
                {
                    line.Id = lineId++;
                }
            })
            .Returns(Task.CompletedTask);

        _service = new PurchaseService(
            _purchases.Object,
            _products.Object,
            _movements.Object,
            _priceHistory.Object,
            _suppliers.Object,
            _unitOfWork.Object,
            _validator.Object);
    }

    private Supplier SetupActiveSupplier(int id = 1)
    {
        var supplier = new Supplier { Id = id, Name = "Proveedor SA" };
        _suppliers.Setup(s => s.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(supplier);
        return supplier;
    }

    private Product SetupProduct(int id, bool isActive = true, int baseUnitId = 10)
    {
        var product = new Product
        {
            Id = id,
            Sku = $"SKU-{id}",
            Name = $"Producto {id}",
            IsActive = isActive,
            BaseUnitId = baseUnitId,
            Category = new Category { Name = "Categoría" },
            BaseUnit = new ProductUnit { Id = baseUnitId, Name = "Unidad", Abbreviation = "u" }
        };

        _products.Setup(p => p.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        return product;
    }

    private static PurchaseFormDto Form(int supplierId, params PurchaseLineFormDto[] lines) =>
        new(supplierId, DateTime.Today, "F-001", null, null, lines);

    [Fact]
    public async Task Cada_linea_genera_una_entrada_con_PurchaseLineId_seteado()
    {
        SetupActiveSupplier();
        SetupProduct(1);
        SetupProduct(2);

        var captured = new List<InventoryMovement>();
        _movements.Setup(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()))
            .Callback<InventoryMovement, CancellationToken>((movement, _) => captured.Add(movement))
            .Returns(Task.CompletedTask);

        var form = Form(1,
            new PurchaseLineFormDto(1, 10m, 5.5m),
            new PurchaseLineFormDto(2, 3m, 20m));

        var result = await _service.RegisterAsync(form);

        result.IsSuccess.Should().BeTrue();
        captured.Should().HaveCount(2);
        captured.Should().OnlyContain(m => m.MovementType == MovementType.Entrada);
        captured.Should().OnlyContain(m => m.PurchaseLineId != null);
    }

    [Fact]
    public async Task Actualiza_el_precio_actual_y_agrega_historial_de_precio()
    {
        SetupActiveSupplier();
        var product = SetupProduct(1);
        product.CurrentPrice = 10m;

        _movements.Setup(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var form = Form(1, new PurchaseLineFormDto(1, 5m, 99m));

        var result = await _service.RegisterAsync(form);

        result.IsSuccess.Should().BeTrue();
        product.CurrentPrice.Should().Be(99m);
        _priceHistory.Verify(h => h.AddAsync(
            It.Is<ProductPriceHistory>(p => p.ProductId == 1 && p.Price == 99m && p.Source == PriceSource.Compra),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Si_falla_la_validacion_de_una_linea_no_se_crea_la_compra_ni_ningun_movimiento()
    {
        SetupActiveSupplier();
        SetupProduct(1);
        SetupProduct(2, isActive: false); // línea inválida: producto inactivo

        var form = Form(1,
            new PurchaseLineFormDto(1, 10m, 5m),
            new PurchaseLineFormDto(2, 3m, 20m));

        var result = await _service.RegisterAsync(form);

        result.IsSuccess.Should().BeFalse();
        _purchases.Verify(p => p.AddAsync(It.IsAny<Purchase>(), It.IsAny<CancellationToken>()), Times.Never);
        _movements.Verify(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Proveedor_inactivo_se_rechaza()
    {
        var supplier = new Supplier { Id = 1, Name = "Proveedor SA", IsActive = false };
        _suppliers.Setup(s => s.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(supplier);
        SetupProduct(1);

        var result = await _service.RegisterAsync(Form(1, new PurchaseLineFormDto(1, 1m, 1m)));

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task El_total_de_la_compra_es_la_suma_de_los_totales_de_linea()
    {
        SetupActiveSupplier();
        SetupProduct(1);
        SetupProduct(2);
        _movements.Setup(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var form = Form(1,
            new PurchaseLineFormDto(1, 2m, 10m),  // 20
            new PurchaseLineFormDto(2, 3m, 5m));  // 15

        var result = await _service.RegisterAsync(form);

        result.Value.TotalAmount.Should().Be(35m);
    }
}
