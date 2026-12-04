using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class PersonService : IPersonService
{
    private readonly IPersonRepository _people;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<PersonFormDto> _validator;

    public PersonService(IPersonRepository people, IUnitOfWork unitOfWork, IValidator<PersonFormDto> validator)
    {
        _people = people;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<PersonDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var people = await _people.GetActiveAsync(cancellationToken);
        return people.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<PersonDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var people = await _people.GetAllOrderedAsync(cancellationToken);
        return people.Select(ToDto).ToList();
    }

    public async Task<Result<PersonDto>> CreateAsync(PersonFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<PersonDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var person = new Person
        {
            FirstName = form.FirstName.Trim(),
            LastName = form.LastName.Trim()
        };

        await _people.AddAsync(person, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(person));
    }

    public async Task<Result<PersonDto>> UpdateAsync(PersonFormDto form, CancellationToken cancellationToken = default)
    {
        if (form.Id is null)
        {
            return Result.Failure<PersonDto>("No se indicó qué persona actualizar.");
        }

        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<PersonDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var person = await _people.GetByIdAsync(form.Id.Value, cancellationToken);
        if (person is null)
        {
            return Result.Failure<PersonDto>("La persona que intenta editar ya no existe.");
        }

        person.FirstName = form.FirstName.Trim();
        person.LastName = form.LastName.Trim();

        _people.Update(person);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(person));
    }

    public async Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var person = await _people.GetByIdAsync(id, cancellationToken);
        if (person is null)
        {
            return Result.Failure("La persona ya no existe.");
        }

        // Borrado lógico: el historial de InventoryMovement donde esta persona
        // figura como responsable nunca se toca (sección 22).
        person.IsActive = false;

        _people.Update(person);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var person = await _people.GetByIdAsync(id, cancellationToken);
        if (person is null)
        {
            return Result.Failure("La persona ya no existe.");
        }

        person.IsActive = true;

        _people.Update(person);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static PersonDto ToDto(Person person) => new(person.Id, person.FirstName, person.LastName, person.IsActive);
}
