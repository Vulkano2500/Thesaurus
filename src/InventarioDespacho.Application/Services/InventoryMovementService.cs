using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class InventoryMovementService : IInventoryMovementService
{
    private static readonly MovementType[] OutgoingTypes =
    {
        MovementType.Consumo, MovementType.Perdida, MovementType.AjusteNegativo, MovementType.Descarte
    };

    private readonly IInventoryMovementRepository _movements;
    private readonly IProductRepository _products;
    private readonly IProductStockCalculator _stockCalculator;
    private readonly AlertEvaluationService _alertEvaluation;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<MovementFormDto> _validator;

    public InventoryMovementService(
        IInventoryMovementRepository movements,
        IProductRepository products,
        IProductStockCalculator stockCalculator,
        AlertEvaluationService alertEvaluation,
        IUnitOfWork unitOfWork,
        IValidator<MovementFormDto> validator)
    {
        _movements = movements;
        _products = products;
        _stockCalculator = stockCalculator;
        _alertEvaluation = alertEvaluation;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<MovementDto>> RegisterAsync(MovementFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<MovementDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var product = await _products.GetByIdWithDetailsAsync(form.ProductId, cancellationToken);
        if (product is null)
        {
            return Result.Failure<MovementDto>("El producto seleccionado ya no existe.");
        }

        if (!product.IsActive)
        {
            return Result.Failure<MovementDto>("No es posible registrar movimientos sobre un producto inactivo.");
        }

        var currentStock = await _stockCalculator.GetCurrentStockAsync(product.Id, cancellationToken);

        if (OutgoingTypes.Contains(form.MovementType) && form.Quantity > currentStock)
        {
            return Result.Failure<MovementDto>(
                $"No fue posible registrar el movimiento. Verifique el stock disponible e inténtelo nuevamente. " +
                $"Disponible: {currentStock:0.############################} {product.BaseUnit.Abbreviation}, solicitado: {form.Quantity:0.############################} {product.BaseUnit.Abbreviation}.");
        }

        var movement = new InventoryMovement
        {
            ProductId = product.Id,
            MovementType = form.MovementType,
            Quantity = form.Quantity,
            UnitId = product.BaseUnitId, // Decisión #5: siempre la unidad base del producto.
            Date = form.Date,
            ResponsiblePersonId = form.ResponsiblePersonId,
            Reason = string.IsNullOrWhiteSpace(form.Reason) ? null : form.Reason.Trim(),
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };

        await _movements.AddAsync(movement, cancellationToken);

        // Stock resultante tras este movimiento, para evaluar alertas ANTES del commit
        // (todo se confirma junto, en una sola transacción — sección 8).
        var isPositive = form.MovementType is MovementType.Entrada or MovementType.Devolucion or MovementType.AjustePositivo;
        var resultingStock = currentStock + (isPositive ? form.Quantity : -form.Quantity);

        await _alertEvaluation.EvaluateStockAlertsAsync(product, resultingStock, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new MovementDto(
            movement.Id,
            movement.MovementType,
            movement.Quantity,
            product.BaseUnit.Abbreviation,
            movement.Date,
            null,
            movement.Reason,
            movement.Notes));
    }

    public async Task<IReadOnlyList<MovementDto>> GetRecentAsync(int productId, int count = 20, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetRecentByProductAsync(productId, count, cancellationToken);

        return movements.Select(m => new MovementDto(
            m.Id,
            m.MovementType,
            m.Quantity,
            m.Unit.Abbreviation,
            m.Date,
            m.ResponsiblePerson is null ? null : $"{m.ResponsiblePerson.FirstName} {m.ResponsiblePerson.LastName}",
            m.Reason,
            m.Notes)).ToList();
    }
}
