using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _suppliers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<SupplierFormDto> _validator;

    public SupplierService(ISupplierRepository suppliers, IUnitOfWork unitOfWork, IValidator<SupplierFormDto> validator)
    {
        _suppliers = suppliers;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<SupplierDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var suppliers = await _suppliers.GetActiveAsync(cancellationToken);
        return suppliers.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<SupplierDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var suppliers = await _suppliers.GetAllOrderedAsync(cancellationToken);
        return suppliers.Select(ToDto).ToList();
    }

    public async Task<Result<SupplierDto>> CreateAsync(SupplierFormDto form, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<SupplierDto>(validation);
        }

        var supplier = new Supplier
        {
            Name = form.Name.Trim(),
            CompanyName = form.CompanyName?.Trim(),
            Phone = form.Phone?.Trim(),
            Email = form.Email?.Trim(),
            Address = form.Address?.Trim(),
            Notes = form.Notes?.Trim()
        };

        await _suppliers.AddAsync(supplier, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(supplier));
    }

    public async Task<Result<SupplierDto>> UpdateAsync(SupplierFormDto form, CancellationToken cancellationToken = default)
    {
        if (form.Id is null)
        {
            return Result.Failure<SupplierDto>("No se indicó qué proveedor actualizar.");
        }

        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<SupplierDto>(validation);
        }

        var supplier = await _suppliers.GetByIdAsync(form.Id.Value, cancellationToken);
        if (supplier is null)
        {
            return Result.Failure<SupplierDto>("El proveedor que intenta editar ya no existe.");
        }

        supplier.Name = form.Name.Trim();
        supplier.CompanyName = form.CompanyName?.Trim();
        supplier.Phone = form.Phone?.Trim();
        supplier.Email = form.Email?.Trim();
        supplier.Address = form.Address?.Trim();
        supplier.Notes = form.Notes?.Trim();

        _suppliers.Update(supplier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(supplier));
    }

    public async Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var supplier = await _suppliers.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return Result.Failure("El proveedor ya no existe.");
        }

        // Borrado lógico: el historial de compras a este proveedor nunca se toca (sección 22).
        supplier.IsActive = false;

        _suppliers.Update(supplier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var supplier = await _suppliers.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return Result.Failure("El proveedor ya no existe.");
        }

        supplier.IsActive = true;

        _suppliers.Update(supplier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<string?> ValidateAsync(SupplierFormDto form, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
        }

        if (await _suppliers.NameExistsAsync(form.Name.Trim(), form.Id, cancellationToken))
        {
            return $"Ya existe un proveedor activo llamado \"{form.Name.Trim()}\".";
        }

        return null;
    }

    private static SupplierDto ToDto(Supplier supplier) => new(
        supplier.Id,
        supplier.Name,
        supplier.CompanyName,
        supplier.Phone,
        supplier.Email,
        supplier.Address,
        supplier.Notes,
        supplier.IsActive);
}
