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
/// Casos mínimos que pide la sección 28 para InventoryMovementService: rechaza
/// una salida mayor al stock disponible con el mensaje exacto de la sección 27;
/// una Entrada nunca valida stock; el movimiento fuerza la unidad base del
/// producto sin importar qué se pida.
/// </summary>
public class InventoryMovementServiceTests
{
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IProductStockCalculator> _stockCalculator = new();
    private readonly Mock<IAlertLogRepository> _alerts = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<MovementFormDto>> _validator = new();
    private readonly InventoryMovementService _service;

    public InventoryMovementServiceTests()
    {
        // Válido por defecto: cada test que necesite un fallo de validación lo
        // pisa explícitamente. Así el resto de los tests ejercitan la lógica de
        // negocio del Service, no la de FluentValidation (que tiene sus propios
        // tests de validador si hicieran falta).
        _validator.Setup(v => v.ValidateAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _alerts.Setup(a => a.GetActiveForProductAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AlertLog>());

        var alertEvaluation = new AlertEvaluationService(_alerts.Object);

        _service = new InventoryMovementService(
            _movements.Object,
            _products.Object,
            _stockCalculator.Object,
            alertEvaluation,
            _unitOfWork.Object,
            _validator.Object);
    }

    private Product SetupProduct(int id = 1, int baseUnitId = 10, bool isActive = true)
    {
        var product = new Product
        {
            Id = id,
            Sku = "SKU-1",
            Name = "Papel A4",
            IsActive = isActive,
            BaseUnitId = baseUnitId,
            Category = new Category { Name = "Papelería" },
            BaseUnit = new ProductUnit { Id = baseUnitId, Name = "Resma", Abbreviation = "res" }
        };

        _products.Setup(p => p.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        return product;
    }

    private static MovementFormDto Form(int productId, MovementType type, decimal quantity) =>
        new(productId, type, quantity, DateTime.Today, null, "Motivo", null);

    [Fact]
    public async Task Rechaza_una_salida_mayor_al_stock_disponible()
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(5m);

        var result = await _service.RegisterAsync(Form(1, MovementType.Consumo, 10m));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Disponible: 5 res");
        result.Error.Should().Contain("solicitado: 10 res");
        _movements.Verify(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(MovementType.Consumo)]
    [InlineData(MovementType.Perdida)]
    [InlineData(MovementType.AjusteNegativo)]
    [InlineData(MovementType.Descarte)]
    public async Task Una_salida_igual_al_stock_disponible_si_se_permite(MovementType type)
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(10m);

        var result = await _service.RegisterAsync(Form(1, type, 10m));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Una_entrada_nunca_valida_stock_aunque_el_stock_actual_sea_cero()
    {
        SetupProduct();
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(0m);

        var result = await _service.RegisterAsync(Form(1, MovementType.Entrada, 1000m));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task El_movimiento_fuerza_la_unidad_base_del_producto()
    {
        var product = SetupProduct(baseUnitId: 42);
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(100m);

        InventoryMovement? captured = null;
        _movements.Setup(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()))
            .Callback<InventoryMovement, CancellationToken>((movement, _) => captured = movement)
            .Returns(Task.CompletedTask);

        await _service.RegisterAsync(Form(1, MovementType.Entrada, 5m));

        captured.Should().NotBeNull();
        captured!.UnitId.Should().Be(product.BaseUnitId);
    }

    [Fact]
    public async Task Rechaza_movimientos_sobre_un_producto_inactivo()
    {
        SetupProduct(isActive: false);

        var result = await _service.RegisterAsync(Form(1, MovementType.Entrada, 1m));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("inactivo");
    }

    [Fact]
    public async Task Producto_inexistente_devuelve_fallo()
    {
        _products.Setup(p => p.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        var result = await _service.RegisterAsync(Form(99, MovementType.Entrada, 1m));

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Formulario_invalido_no_llega_a_consultar_el_producto()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { new ValidationFailure("Quantity", "La cantidad debe ser mayor a cero.") }));

        var result = await _service.RegisterAsync(Form(1, MovementType.Entrada, -1m));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("cantidad debe ser mayor a cero");
        _products.Verify(p => p.GetByIdWithDetailsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
