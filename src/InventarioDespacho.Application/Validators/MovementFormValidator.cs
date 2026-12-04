using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class MovementFormValidator : AbstractValidator<MovementFormDto>
{
    public MovementFormValidator()
    {
        RuleFor(f => f.ProductId)
            .GreaterThan(0).WithMessage("Debe seleccionar un producto.");

        RuleFor(f => f.Quantity)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor que cero.");

        RuleFor(f => f.Reason)
            .MaximumLength(250).WithMessage("El motivo no puede superar los 250 caracteres.");

        RuleFor(f => f.Notes)
            .MaximumLength(500).WithMessage("Las observaciones no pueden superar los 500 caracteres.");
    }
}
