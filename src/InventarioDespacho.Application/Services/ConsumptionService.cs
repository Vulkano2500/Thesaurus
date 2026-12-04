using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa el flujo de la sección 9 y la sección G del documento de
/// arquitectura: varias líneas de consumo, cada una un InventoryMovement de tipo
/// Consumo, todas con el mismo BatchId (correlación visual, no una relación a
/// otra tabla — decisión #2 de la sección 0). No hay ConsumptionSession: la
/// atomicidad "todo o nada" se logra simplemente no llamando a
/// IUnitOfWork.SaveChangesAsync hasta validar TODAS las líneas.
/// </summary>
public class ConsumptionService : IConsumptionService
{
    private readonly IProductRepository _products;
    private readonly IPersonRepository _people;
    private readonly IInventoryMovementRepository _movements;
    private readonly IProductStockCalculator _stockCalculator;
    private readonly AlertEvaluationService _alertEvaluation;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ConsumptionFormDto> _validator;

    public ConsumptionService(
        IProductRepository products,
        IPersonRepository people,
        IInventoryMovementRepository movements,
        IProductStockCalculator stockCalculator,
        AlertEvaluationService alertEvaluation,
        IUnitOfWork unitOfWork,
        IValidator<ConsumptionFormDto> validator)
    {
        _products = products;
        _people = people;
        _movements = movements;
        _stockCalculator = stockCalculator;
        _alertEvaluation = alertEvaluation;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<ConsumptionResultDto>> RegisterAsync(ConsumptionFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<ConsumptionResultDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var person = await _people.GetByIdAsync(form.PersonId, cancellationToken);
        if (person is null || !person.IsActive)
        {
            return Result.Failure<ConsumptionResultDto>("La persona seleccionada ya no está activa.");
        }

        // Primera pasada: validar TODAS las líneas antes de crear ningún movimiento.
        // Si una sola falla, no se guarda nada (todo o nada, sección 9).
        var validatedLines = new List<(Product Product, decimal Quantity, decimal ResultingStock)>();

        foreach (var line in form.Lines)
        {
            var product = await _products.GetByIdWithDetailsAsync(line.ProductId, cancellationToken);
            if (product is null)
            {
                return Result.Failure<ConsumptionResultDto>("Uno de los productos seleccionados ya no existe.");
            }

            if (!product.IsActive)
            {
                return Result.Failure<ConsumptionResultDto>($"No es posible registrar consumo de \"{product.Name}\": el producto está inactivo.");
            }

            if (product.ProductType == ProductType.Reutilizable)
            {
                return Result.Failure<ConsumptionResultDto>(
                    $"\"{product.Name}\" es un producto reutilizable; no se le registra consumo, solo cambios de estado.");
            }

            var currentStock = await _stockCalculator.GetCurrentStockAsync(product.Id, cancellationToken);
            if (line.Quantity > currentStock)
            {
                return Result.Failure<ConsumptionResultDto>(
                    $"No fue posible registrar el consumo. Stock insuficiente de \"{product.Name}\": " +
                    $"disponible {currentStock:0.############################} {product.BaseUnit.Abbreviation}, solicitado {line.Quantity:0.############################} {product.BaseUnit.Abbreviation}.");
            }

            validatedLines.Add((product, line.Quantity, currentStock - line.Quantity));
        }

        // Segunda pasada: ya está todo validado, se crean los movimientos y se
        // evalúan las alertas resultantes, todo dentro de la misma transacción.
        var batchId = Guid.NewGuid();

        foreach (var (product, quantity, resultingStock) in validatedLines)
        {
            var movement = new InventoryMovement
            {
                ProductId = product.Id,
                MovementType = MovementType.Consumo,
                Quantity = quantity,
                UnitId = product.BaseUnitId,
                Date = form.Date,
                ResponsiblePersonId = person.Id,
                Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim(),
                BatchId = batchId
            };

            await _movements.AddAsync(movement, cancellationToken);
            await _alertEvaluation.EvaluateStockAlertsAsync(product, resultingStock, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new ConsumptionResultDto(batchId, $"{person.FirstName} {person.LastName}", validatedLines.Count));
    }
}
