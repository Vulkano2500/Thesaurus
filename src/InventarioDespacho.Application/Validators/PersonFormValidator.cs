using FluentValidation;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Validators;

public class PersonFormValidator : AbstractValidator<PersonFormDto>
{
    public PersonFormValidator()
    {
        RuleFor(f => f.FirstName)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(f => f.LastName)
            .NotEmpty().WithMessage("El apellido es obligatorio.")
            .MaximumLength(100).WithMessage("El apellido no puede superar los 100 caracteres.");
    }
}
