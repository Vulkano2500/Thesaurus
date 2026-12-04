using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class ProductFormValidator : AbstractValidator<ProductFormDto>
{
    public ProductFormValidator()
    {
        RuleFor(f => f.Sku)
            .MaximumLength(50).WithMessage("El código/SKU no puede superar los 50 caracteres.");

        RuleFor(f => f.Name)
            .NotEmpty().WithMessage("El nombre del producto es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar los 150 caracteres.");

        RuleFor(f => f.CategoryId)
            .GreaterThan(0).WithMessage("Debe seleccionar una categoría.");

        RuleFor(f => f.BaseUnitId)
            .GreaterThan(0).WithMessage("Debe seleccionar una unidad de medida.");

        RuleFor(f => f.MinStock)
            .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.");

        RuleFor(f => f.RecommendedStock)
            .GreaterThanOrEqualTo(f => f.MinStock)
            .WithMessage("El stock recomendado no puede ser menor que el stock mínimo.");

        RuleFor(f => f.MaxStock)
            .GreaterThanOrEqualTo(f => f.RecommendedStock)
            .WithMessage("El stock máximo no puede ser menor que el stock recomendado.");

        RuleFor(f => f.CurrentPrice)
            .GreaterThanOrEqualTo(0).WithMessage("El precio no puede ser negativo.");

        // La presentación (ej. "paquete de 250 g") es opcional, pero si se
        // completa uno de los dos campos tiene que venir el otro — no tiene
        // sentido un tamaño sin unidad, ni una unidad sin tamaño.
        RuleFor(f => f.PresentationSize)
            .GreaterThan(0).WithMessage("El tamaño de la presentación debe ser mayor que cero.")
            .When(f => f.PresentationSize is not null);

        RuleFor(f => f.PresentationUnitId)
            .NotNull().WithMessage("Si indicás el tamaño de la presentación, también tenés que elegir su unidad.")
            .When(f => f.PresentationSize is not null);

        RuleFor(f => f.PresentationSize)
            .NotNull().WithMessage("Si elegís una unidad de presentación, también tenés que indicar su tamaño.")
            .When(f => f.PresentationUnitId is not null);
    }
}
