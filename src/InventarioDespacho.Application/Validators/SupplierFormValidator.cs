using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class SupplierFormValidator : AbstractValidator<SupplierFormDto>
{
    public SupplierFormValidator()
    {
        RuleFor(f => f.Name)
            .NotEmpty().WithMessage("El nombre del proveedor es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar los 150 caracteres.");

        RuleFor(f => f.CompanyName).MaximumLength(150);
        RuleFor(f => f.Phone).MaximumLength(30);
        RuleFor(f => f.Email).EmailAddress().When(f => !string.IsNullOrWhiteSpace(f.Email)).WithMessage("El email no es válido.");
        RuleFor(f => f.Address).MaximumLength(250);
        RuleFor(f => f.Notes).MaximumLength(500);
    }
}
