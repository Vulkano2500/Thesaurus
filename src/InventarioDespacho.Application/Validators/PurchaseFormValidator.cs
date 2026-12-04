using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class PurchaseLineFormValidator : AbstractValidator<PurchaseLineFormDto>
{
    public PurchaseLineFormValidator()
    {
        RuleFor(l => l.ProductId).GreaterThan(0).WithMessage("Debe seleccionar un producto.");
        RuleFor(l => l.Quantity).GreaterThan(0).WithMessage("La cantidad debe ser mayor que cero.");
        RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0).WithMessage("El precio unitario no puede ser negativo.");
    }
}

public class PurchaseFormValidator : AbstractValidator<PurchaseFormDto>
{
    public PurchaseFormValidator()
    {
        RuleFor(f => f.SupplierId).GreaterThan(0).WithMessage("Debe seleccionar un proveedor.");

        RuleFor(f => f.Lines).NotEmpty().WithMessage("Debe agregar al menos un producto a la compra.");

        RuleForEach(f => f.Lines).SetValidator(new PurchaseLineFormValidator());

        RuleFor(f => f.Lines)
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("No puede repetir el mismo producto en dos líneas; combine la cantidad en una sola línea.")
            .When(f => f.Lines.Count > 0);

        RuleFor(f => f.InvoiceNumber).MaximumLength(50);
        RuleFor(f => f.Notes).MaximumLength(500);
    }
}
