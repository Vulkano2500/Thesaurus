using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class ConsumptionLineFormValidator : AbstractValidator<ConsumptionLineFormDto>
{
    public ConsumptionLineFormValidator()
    {
        RuleFor(l => l.ProductId).GreaterThan(0).WithMessage("Debe seleccionar un producto.");
        RuleFor(l => l.Quantity).GreaterThan(0).WithMessage("La cantidad debe ser mayor que cero.");
    }
}

public class ConsumptionFormValidator : AbstractValidator<ConsumptionFormDto>
{
    public ConsumptionFormValidator()
    {
        RuleFor(f => f.PersonId)
            .GreaterThan(0).WithMessage("Debe seleccionar una persona.");

        RuleFor(f => f.Lines)
            .NotEmpty().WithMessage("Debe agregar al menos un producto al consumo.");

        RuleForEach(f => f.Lines).SetValidator(new ConsumptionLineFormValidator());

        RuleFor(f => f.Lines)
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("No puede registrar el mismo producto dos veces en un mismo consumo; combine la cantidad en una sola línea.")
            .When(f => f.Lines.Count > 0);

        RuleFor(f => f.Notes)
            .MaximumLength(500).WithMessage("Las observaciones no pueden superar los 500 caracteres.");
    }
}
