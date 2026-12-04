using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class AssetUnitFormValidator : AbstractValidator<AssetUnitFormDto>
{
    public AssetUnitFormValidator()
    {
        RuleFor(f => f.ProductId)
            .GreaterThan(0).WithMessage("Seleccioná un producto.");

        RuleFor(f => f.AssetCode)
            .MaximumLength(50).WithMessage("El código no puede superar los 50 caracteres.")
            .When(f => f.AssetCode is not null);

        RuleFor(f => f.Notes)
            .MaximumLength(500).WithMessage("Las notas no pueden superar los 500 caracteres.");
    }
}
