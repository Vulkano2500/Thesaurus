using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class CategoryFormValidator : AbstractValidator<CategoryFormDto>
{
    public CategoryFormValidator()
    {
        RuleFor(f => f.Name)
            .NotEmpty().WithMessage("El nombre de la categoría es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no puede superar los 150 caracteres.");

        RuleFor(f => f.Description)
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");

        RuleFor(f => f.ParentCategoryId)
            .Must((form, parentId) => parentId != form.Id)
            .WithMessage("Una categoría no puede ser su propia categoría padre.")
            .When(f => f.Id is not null && f.ParentCategoryId is not null);
    }
}
