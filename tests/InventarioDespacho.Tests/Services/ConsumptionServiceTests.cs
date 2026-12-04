using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Application.Validators;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para ConsumptionService: todo-o-nada
/// (si una línea de varias falla, no se guarda ninguna), rechaza productos
/// duplicados en el mismo consumo (cubierto por ConsumptionFormValidator, que
/// se usa real en el test correspondiente en vez de mockeado), y rechaza
/// consumo sobre un producto Reutilizable.
/// </summary>
public class ConsumptionServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IPersonRepository> _people = new();
    private readonly Mock<IInventoryMovementRepository> _movements = new();
    private readonly Mock<IProductStockCalculator> _stockCalculator = new();
    private readonly Mock<IAlertLogRepository> _alerts = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<ConsumptionFormDto>> _validator = new();

    public ConsumptionServiceTests()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<ConsumptionFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _alerts.Setup(a => a.GetActiveForProductAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AlertLog>());
    }

    private ConsumptionService BuildService(IValidator<ConsumptionFormDto>? validator = null) => new(
        _products.Object,
        _people.Object,
        _movements.Object,
        _stockCalculator.Object,
        new AlertEvaluationService(_alerts.Object),
        _unitOfWork.Object,
        validator ?? _validator.Object);

    private Person SetupActivePerson(int id = 1)
    {
        var person = new Person { Id = id, FirstName = "Ana", LastName = "Gómez" };
        _people.Setup(p => p.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(person);
        return person;
    }

    private Product SetupProduct(int id, ProductType type = ProductType.Consumible, bool isActive = true, decimal stock = 100m)
    {
        var product = new Product
        {
            Id = id,
            Sku = $"SKU-{id}",
            Name = $"Producto {id}",
            ProductType = type,
            IsActive = isActive,
            Category = new Category { Name = "Categoría" },
            BaseUnit = new ProductUnit { Name = "Unidad", Abbreviation = "u" }
        };

        _products.Setup(p => p.GetByIdWithDetailsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        _stockCalculator.Setup(s => s.GetCurrentStockAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(stock);

        return product;
    }

    private static ConsumptionFormDto Form(int personId, params ConsumptionLineFormDto[] lines) =>
        new(personId, DateTime.Today, null, lines);

    [Fact]
    public async Task Si_una_linea_de_varias_falla_no_se_guarda_ninguna()
    {
        var service = BuildService();
        SetupActivePerson();
        SetupProduct(1, stock: 100m); // línea válida
        SetupProduct(2, stock: 1m);   // línea que va a fallar por stock insuficiente

        var form = Form(1,
            new ConsumptionLineFormDto(1, 10m),
            new ConsumptionLineFormDto(2, 50m));

        var result = await service.RegisterAsync(form);

        result.IsSuccess.Should().BeFalse();
        _movements.Verify(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Todas_las_lineas_validas_se_guardan_con_el_mismo_BatchId()
    {
        var service = BuildService();
        SetupActivePerson();
        SetupProduct(1, stock: 100m);
        SetupProduct(2, stock: 50m);

        var captured = new List<InventoryMovement>();
        _movements.Setup(m => m.AddAsync(It.IsAny<InventoryMovement>(), It.IsAny<CancellationToken>()))
            .Callback<InventoryMovement, CancellationToken>((movement, _) => captured.Add(movement))
            .Returns(Task.CompletedTask);

        var form = Form(1,
            new ConsumptionLineFormDto(1, 10m),
            new ConsumptionLineFormDto(2, 5m));

        var result = await service.RegisterAsync(form);

        result.IsSuccess.Should().BeTrue();
        captured.Should().HaveCount(2);
        captured.Select(m => m.BatchId).Distinct().Should().HaveCount(1);
        captured.Should().OnlyContain(m => m.MovementType == MovementType.Consumo);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rechaza_consumo_sobre_un_producto_reutilizable()
    {
        var service = BuildService();
        SetupActivePerson();
        SetupProduct(1, type: ProductType.Reutilizable);

        var result = await service.RegisterAsync(Form(1, new ConsumptionLineFormDto(1, 1m)));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("reutilizable");
    }

    [Fact]
    public async Task Rechaza_productos_duplicados_en_el_mismo_consumo()
    {
        // Este caso ejercita el validador real (no mockeado): la regla vive en
        // ConsumptionFormValidator, no en el Service.
        var service = BuildService(new ConsumptionFormValidator());
        SetupActivePerson();

        var form = Form(1,
            new ConsumptionLineFormDto(1, 5m),
            new ConsumptionLineFormDto(1, 3m));

        var result = await service.RegisterAsync(form);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("mismo producto dos veces");
    }

    [Fact]
    public async Task Persona_inactiva_se_rechaza()
    {
        var service = BuildService();
        var person = new Person { Id = 1, FirstName = "Ana", LastName = "Gómez", IsActive = false };
        _people.Setup(p => p.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(person);
        SetupProduct(1);

        var result = await service.RegisterAsync(Form(1, new ConsumptionLineFormDto(1, 1m)));

        result.IsSuccess.Should().BeFalse();
    }
}
