using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa el flujo del portal de solicitudes de suministro (ver documento
/// de implementación del portal, Paso 5). ⚠️ Este archivo debe conservar el
/// <c>using InventarioDespacho.Application.Interfaces;</c> — la ausencia de esa
/// línea ya causó al menos dos errores de compilación anteriores en este mismo
/// proyecto.
/// </summary>
public class SupplyRequestService : ISupplyRequestService
{
    private const string TrackingCodePrefix = "SOL-";

    private readonly ISupplyRequestRepository _requests;
    private readonly IProductRepository _products;
    private readonly IInventoryMovementService _movementService;
    private readonly ISupplyRequestNotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<SupplyRequestFormDto> _validator;

    public SupplyRequestService(
        ISupplyRequestRepository requests,
        IProductRepository products,
        IInventoryMovementService movementService,
        ISupplyRequestNotifier notifier,
        IUnitOfWork unitOfWork,
        IValidator<SupplyRequestFormDto> validator)
    {
        _requests = requests;
        _products = products;
        _movementService = movementService;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<SupplyRequestResultDto>> CreateAsync(SupplyRequestFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<SupplyRequestResultDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        Product? product = null;
        if (form.ProductId is not null)
        {
            product = await _products.GetByIdWithDetailsAsync(form.ProductId.Value, cancellationToken);
            if (product is null || !product.IsActive)
            {
                return Result.Failure<SupplyRequestResultDto>("El producto seleccionado ya no está disponible en el catálogo.");
            }
        }

        var request = new SupplyRequest
        {
            RequestedByName = form.RequestedByName.Trim(),
            ProductId = product?.Id,
            Description = form.Description.Trim(),
            Quantity = form.Quantity,
            Status = SupplyRequestStatus.Pendiente,
            // Placeholder temporal: el código legible final (SOL-0007) necesita
            // el Id autoincremental, que recién existe después del primer
            // SaveChanges — mismo patrón de dos pasos que ya usa PurchaseService
            // para las líneas de compra, dentro de la misma transacción.
            TrackingCode = Guid.NewGuid().ToString("N")
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _requests.AddAsync(request, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            request.TrackingCode = $"{TrackingCodePrefix}{request.Id:0000}";
            _requests.Update(request);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        // Antes solo se notificaba al Aprobar/Rechazar (para la página
        // "/estado/{codigo}" del solicitante). También hace falta acá: es la
        // única forma de que la vista "Solicitudes" del escritorio se entere
        // de una solicitud nueva creada desde el portal sin tener que
        // reiniciar la app — ver SupplyRequestsViewModel, que se suscribe a
        // este mismo evento.
        _notifier.NotifyChanged(request.Id);

        return Result.Success(new SupplyRequestResultDto(request.Id, request.TrackingCode));
    }

    public async Task<IReadOnlyList<SupplyRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default)
    {
        var requests = await _requests.GetPendingAsync(cancellationToken);
        return requests.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<SupplyRequestDto>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        var requests = await _requests.GetRecentAsync(count, cancellationToken);
        return requests.Select(ToDto).ToList();
    }

    public async Task<SupplyRequestDto?> GetByTrackingCodeAsync(string trackingCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(trackingCode))
        {
            return null;
        }

        var request = await _requests.GetByTrackingCodeAsync(trackingCode.Trim().ToUpperInvariant(), cancellationToken);
        return request is null ? null : ToDto(request);
    }

    public async Task<Result> ApproveAsync(int id, string? notes, CancellationToken cancellationToken = default)
    {
        var request = await _requests.GetByIdWithDetailsAsync(id, cancellationToken);
        if (request is null)
        {
            return Result.Failure("La solicitud ya no existe.");
        }

        if (request.Status != SupplyRequestStatus.Pendiente)
        {
            return Result.Failure("Esta solicitud ya fue revisada anteriormente.");
        }

        // Si está vinculada a un producto del catálogo, se genera el consumo
        // ANTES de marcar la solicitud como aprobada: si el stock resulta
        // insuficiente (validación que ya hace IInventoryMovementService, sin
        // duplicarla acá), la solicitud debe seguir Pendiente en vez de quedar
        // "aprobada" sin que el descuento de stock se haya podido concretar.
        if (request.ProductId is not null)
        {
            var movementForm = new MovementFormDto(
                request.ProductId.Value,
                MovementType.Consumo,
                request.Quantity,
                DateTime.Now,
                null, // Sin persona responsable: el portal no vincula a Person (ver comentario en SupplyRequest.RequestedByName).
                "Solicitud de suministro aprobada",
                $"Solicitado por {request.RequestedByName} (código {request.TrackingCode}).");

            var movementResult = await _movementService.RegisterAsync(movementForm, cancellationToken);
            if (!movementResult.IsSuccess)
            {
                // Result garantiza Error no nulo cuando IsSuccess es false, pero el
                // tipo sigue siendo string? — el fallback es solo para conformar al
                // análisis de nulabilidad (WarningsAsErrors=Nullable en este
                // proyecto), nunca debería mostrarse en la práctica.
                return Result.Failure(movementResult.Error ?? "No se pudo generar el movimiento de inventario.");
            }

            request.GeneratedMovementId = movementResult.Value.Id;
        }

        request.Status = SupplyRequestStatus.Aprobada;
        request.ReviewedAt = DateTime.Now;
        request.ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        _requests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _notifier.NotifyChanged(request.Id);

        return Result.Success();
    }

    public async Task<Result> RejectAsync(int id, string? notes, CancellationToken cancellationToken = default)
    {
        var request = await _requests.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return Result.Failure("La solicitud ya no existe.");
        }

        if (request.Status != SupplyRequestStatus.Pendiente)
        {
            return Result.Failure("Esta solicitud ya fue revisada anteriormente.");
        }

        request.Status = SupplyRequestStatus.Rechazada;
        request.ReviewedAt = DateTime.Now;
        request.ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        _requests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _notifier.NotifyChanged(request.Id);

        return Result.Success();
    }

    private static SupplyRequestDto ToDto(SupplyRequest request) => new(
        request.Id,
        request.RequestedByName,
        request.ProductId,
        request.Product?.Name,
        request.Description,
        request.Quantity,
        request.Product?.BaseUnit?.Abbreviation,
        request.Status,
        request.RequestedAt,
        request.ReviewedAt,
        request.ReviewNotes,
        request.TrackingCode);
}