using FluentValidation;
using FluentValidation.Results;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;
using FluentAssertions;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos del servicio de solicitudes del portal: generación de código
/// de seguimiento legible, no duplicar la lógica de InventoryMovement al
/// aprobar (se reutiliza IInventoryMovementService, mockeado acá), y que un
/// stock insuficiente al aprobar deja la solicitud en Pendiente en vez de
/// "aprobada a medias".
/// </summary>
public class SupplyRequestServiceTests
{
    private readonly Mock<ISupplyRequestRepository> _requests = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IInventoryMovementService> _movementService = new();
    private readonly Mock<ISupplyRequestNotifier> _notifier = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<SupplyRequestFormDto>> _validator = new();
    private readonly SupplyRequestService _service;

    public SupplyRequestServiceTests()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<SupplyRequestFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _unitOfWork.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((operation, ct) => operation(ct));

        var nextId = 7; // arbitrario, para verificar el padding a 4 dígitos (SOL-0007).
        _requests.Setup(r => r.AddAsync(It.IsAny<SupplyRequest>(), It.IsAny<CancellationToken>()))
            .Callback<SupplyRequest, CancellationToken>((request, _) => request.Id = nextId)
            .Returns(Task.CompletedTask);

        _service = new SupplyRequestService(
            _requests.Object,
            _products.Object,
            _movementService.Object,
            _notifier.Object,
            _unitOfWork.Object,
            _validator.Object);
    }

    [Fact]
    public async Task Crea_una_solicitud_libre_sin_producto_vinculado_con_codigo_legible()
    {
        var form = new SupplyRequestFormDto("María Pérez", null, "Pilas AA para el control del A/A", 4);

        var result = await _service.CreateAsync(form);

        result.IsSuccess.Should().BeTrue();
        result.Value.TrackingCode.Should().Be("SOL-0007");
        _requests.Verify(r => r.AddAsync(It.IsAny<SupplyRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2)); // guardar + fijar el código final.
    }

    [Fact]
    public async Task Rechaza_la_creacion_si_el_producto_vinculado_no_existe()
    {
        _products.Setup(p => p.GetByIdWithDetailsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        var form = new SupplyRequestFormDto("María Pérez", 99, "Algo del catálogo", 1);

        var result = await _service.CreateAsync(form);

        result.IsSuccess.Should().BeFalse();
        _requests.Verify(r => r.AddAsync(It.IsAny<SupplyRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Formulario_invalido_no_llega_a_guardar_nada()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<SupplyRequestFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[] { new ValidationFailure("Quantity", "La cantidad debe ser mayor que cero.") }));

        var result = await _service.CreateAsync(new SupplyRequestFormDto("Ana", null, "Algo", -1));

        result.IsSuccess.Should().BeFalse();
        _requests.Verify(r => r.AddAsync(It.IsAny<SupplyRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static SupplyRequest PendingRequestWithProduct(int productId, decimal quantity = 4) => new()
    {
        Id = 1,
        RequestedByName = "María Pérez",
        ProductId = productId,
        Product = new Product
        {
            Id = productId,
            Sku = "SKU-1",
            Name = "Pilas AA",
            BaseUnit = new ProductUnit { Name = "Unidad", Abbreviation = "u" }
        },
        Description = "Pilas AA",
        Quantity = quantity,
        Status = SupplyRequestStatus.Pendiente,
        TrackingCode = "SOL-0001"
    };

    [Fact]
    public async Task Aprobar_una_solicitud_vinculada_a_un_producto_genera_un_consumo_reutilizando_el_servicio_de_movimientos()
    {
        var request = PendingRequestWithProduct(productId: 1);
        _requests.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        _movementService.Setup(m => m.RegisterAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new MovementDto(55, MovementType.Consumo, 4, "u", DateTime.Now, null, null, null)));

        var result = await _service.ApproveAsync(1, "Entregado en mano");

        result.IsSuccess.Should().BeTrue();
        request.Status.Should().Be(SupplyRequestStatus.Aprobada);
        request.GeneratedMovementId.Should().Be(55);
        _movementService.Verify(m => m.RegisterAsync(
            It.Is<MovementFormDto>(f => f.ProductId == 1 && f.MovementType == MovementType.Consumo && f.Quantity == 4),
            It.IsAny<CancellationToken>()), Times.Once);
        _notifier.Verify(n => n.NotifyChanged(1), Times.Once);
    }

    [Fact]
    public async Task Si_el_stock_es_insuficiente_la_solicitud_queda_pendiente_y_no_se_notifica()
    {
        var request = PendingRequestWithProduct(productId: 1, quantity: 1000);
        _requests.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        _movementService.Setup(m => m.RegisterAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<MovementDto>("Stock insuficiente. Disponible: 5 u, solicitado: 1000 u."));

        var result = await _service.ApproveAsync(1, null);

        result.IsSuccess.Should().BeFalse();
        request.Status.Should().Be(SupplyRequestStatus.Pendiente);
        request.GeneratedMovementId.Should().BeNull();
        _notifier.Verify(n => n.NotifyChanged(It.IsAny<int>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Aprobar_una_solicitud_libre_sin_producto_no_genera_ningun_movimiento()
    {
        var request = new SupplyRequest
        {
            Id = 2,
            RequestedByName = "Juan",
            Description = "Algo que no está en el catálogo",
            Quantity = 1,
            Status = SupplyRequestStatus.Pendiente,
            TrackingCode = "SOL-0002"
        };
        _requests.Setup(r => r.GetByIdWithDetailsAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        var result = await _service.ApproveAsync(2, null);

        result.IsSuccess.Should().BeTrue();
        _movementService.Verify(m => m.RegisterAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()), Times.Never);
        _notifier.Verify(n => n.NotifyChanged(2), Times.Once);
    }

    [Fact]
    public async Task No_se_puede_revisar_dos_veces_la_misma_solicitud()
    {
        var request = PendingRequestWithProduct(productId: 1);
        request.Status = SupplyRequestStatus.Aprobada;
        _requests.Setup(r => r.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _requests.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        var approveResult = await _service.ApproveAsync(1, null);
        var rejectResult = await _service.RejectAsync(1, null);

        approveResult.IsSuccess.Should().BeFalse();
        rejectResult.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Rechazar_cambia_el_estado_y_notifica_sin_tocar_movimientos()
    {
        var request = PendingRequestWithProduct(productId: 1);
        _requests.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);

        var result = await _service.RejectAsync(1, "No es prioritario por ahora");

        result.IsSuccess.Should().BeTrue();
        request.Status.Should().Be(SupplyRequestStatus.Rechazada);
        request.ReviewNotes.Should().Be("No es prioritario por ahora");
        _movementService.Verify(m => m.RegisterAsync(It.IsAny<MovementFormDto>(), It.IsAny<CancellationToken>()), Times.Never);
        _notifier.Verify(n => n.NotifyChanged(1), Times.Once);
    }

    [Fact]
    public async Task Buscar_por_codigo_inexistente_devuelve_null()
    {
        _requests.Setup(r => r.GetByTrackingCodeAsync("SOL-9999", It.IsAny<CancellationToken>())).ReturnsAsync((SupplyRequest?)null);

        var result = await _service.GetByTrackingCodeAsync("sol-9999");

        result.Should().BeNull();
    }
}
