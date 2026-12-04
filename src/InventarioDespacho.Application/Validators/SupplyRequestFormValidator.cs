using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class SupplyRequestFormValidator : AbstractValidator<SupplyRequestFormDto>
{
    public SupplyRequestFormValidator()
    {
        RuleFor(f => f.RequestedByName)
            .NotEmpty().WithMessage("Decinos tu nombre para poder identificar el pedido.")
            .MaximumLength(150).WithMessage("El nombre no puede superar los 150 caracteres.");

        RuleFor(f => f.Description)
            .NotEmpty().WithMessage("Contanos qué necesitás.")
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");

        RuleFor(f => f.Quantity)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor que cero.");

        RuleFor(f => f.ProductId)
            .GreaterThan(0).WithMessage("Producto inválido.")
            .When(f => f.ProductId is not null);
    }
}
