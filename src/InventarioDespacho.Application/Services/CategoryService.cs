using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CategoryFormDto> _validator;

    public CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork, IValidator<CategoryFormDto> validator)
    {
        _categories = categories;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categories.GetActiveAsync(cancellationToken);
        return categories.Select(ToDto).ToList();
    }

    public async Task<Result<CategoryDto>> CreateAsync(CategoryFormDto form, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<CategoryDto>(validation);
        }

        var category = new Category
        {
            Name = form.Name.Trim(),
            Description = form.Description?.Trim(),
            ParentCategoryId = form.ParentCategoryId
        };

        await _categories.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _categories.GetByIdAsync(category.Id, cancellationToken);
        return Result.Success(ToDto(saved!));
    }

    public async Task<Result<CategoryDto>> UpdateAsync(CategoryFormDto form, CancellationToken cancellationToken = default)
    {
        if (form.Id is null)
        {
            return Result.Failure<CategoryDto>("No se indicó qué categoría actualizar.");
        }

        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<CategoryDto>(validation);
        }

        var category = await _categories.GetByIdAsync(form.Id.Value, cancellationToken);
        if (category is null)
        {
            return Result.Failure<CategoryDto>("La categoría que intenta editar ya no existe.");
        }

        category.Name = form.Name.Trim();
        category.Description = form.Description?.Trim();
        category.ParentCategoryId = form.ParentCategoryId;

        _categories.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(category));
    }

    public async Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return Result.Failure("La categoría ya no existe.");
        }

        if (await _categories.HasActiveSubCategoriesAsync(id, cancellationToken))
        {
            return Result.Failure("No es posible desactivar esta categoría: tiene subcategorías activas.");
        }

        if (await _categories.HasActiveProductsAsync(id, cancellationToken))
        {
            return Result.Failure("No es posible desactivar esta categoría: tiene productos activos asociados.");
        }

        category.IsActive = false;
        _categories.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<string?> ValidateAsync(CategoryFormDto form, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
        }

        if (await _categories.NameExistsAsync(form.Name.Trim(), form.Id, cancellationToken))
        {
            return $"Ya existe una categoría activa llamada \"{form.Name.Trim()}\".";
        }

        return null;
    }

    private static CategoryDto ToDto(Category category) => new(
        category.Id,
        category.Name,
        category.Description,
        category.ParentCategoryId,
        category.ParentCategory?.Name,
        category.IsActive);
}
