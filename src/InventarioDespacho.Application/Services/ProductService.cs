using System.Text;
using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ProductFormDto> _validator;

    public ProductService(
        IProductRepository products, ICategoryRepository categories, IUnitOfWork unitOfWork, IValidator<ProductFormDto> validator)
    {
        _products = products;
        _categories = categories;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(
        string? searchText, int? categoryId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var products = await _products.SearchAsync(searchText, categoryId, includeInactive, cancellationToken);
        return products.Select(ToDto).ToList();
    }

    public async Task<Result<ProductFormDto>> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdWithDetailsAsync(id, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductFormDto>("El producto ya no existe.");
        }

        var form = new ProductFormDto(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.CategoryId,
            product.BaseUnitId,
            product.ProductType,
            product.TrackIndividualUnits,
            product.MinStock,
            product.RecommendedStock,
            product.MaxStock,
            product.CurrentPrice,
            product.Brand,
            product.Model,
            product.Location,
            product.ExpirationDate,
            product.PresentationSize,
            product.PresentationUnitId);

        return Result.Success(form);
    }

    public async Task<Result<ProductDto>> CreateAsync(ProductFormDto form, CancellationToken cancellationToken = default)
    {
        form = form with { Sku = await ResolveSkuAsync(form.Sku, form.CategoryId, cancellationToken) };

        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<ProductDto>(validation);
        }

        var product = new Product
        {
            Sku = form.Sku.Trim(),
            Name = form.Name.Trim(),
            Description = form.Description?.Trim(),
            CategoryId = form.CategoryId,
            BaseUnitId = form.BaseUnitId,
            ProductType = form.ProductType,
            TrackIndividualUnits = form.ProductType == ProductType.Reutilizable && form.TrackIndividualUnits,
            MinStock = form.MinStock,
            RecommendedStock = form.RecommendedStock,
            MaxStock = form.MaxStock,
            CurrentPrice = form.CurrentPrice,
            Brand = form.Brand?.Trim(),
            Model = form.Model?.Trim(),
            Location = form.Location?.Trim(),
            ExpirationDate = form.ExpirationDate,
            PresentationSize = form.PresentationSize,
            PresentationUnitId = form.PresentationUnitId
        };

        await _products.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _products.GetByIdWithDetailsAsync(product.Id, cancellationToken);
        return Result.Success(ToDto(saved!));
    }

    public async Task<Result<ProductDto>> UpdateAsync(ProductFormDto form, CancellationToken cancellationToken = default)
    {
        if (form.Id is null)
        {
            return Result.Failure<ProductDto>("No se indicó qué producto actualizar.");
        }

        form = form with { Sku = await ResolveSkuAsync(form.Sku, form.CategoryId, cancellationToken) };

        var validation = await ValidateAsync(form, cancellationToken);
        if (validation is not null)
        {
            return Result.Failure<ProductDto>(validation);
        }

        var product = await _products.GetByIdAsync(form.Id.Value, cancellationToken);
        if (product is null)
        {
            return Result.Failure<ProductDto>("El producto que intenta editar ya no existe.");
        }

        product.Sku = form.Sku.Trim();
        product.Name = form.Name.Trim();
        product.Description = form.Description?.Trim();
        product.CategoryId = form.CategoryId;
        product.BaseUnitId = form.BaseUnitId;
        product.ProductType = form.ProductType;
        product.TrackIndividualUnits = form.ProductType == ProductType.Reutilizable && form.TrackIndividualUnits;
        product.MinStock = form.MinStock;
        product.RecommendedStock = form.RecommendedStock;
        product.MaxStock = form.MaxStock;
        product.CurrentPrice = form.CurrentPrice;
        product.Brand = form.Brand?.Trim();
        product.Model = form.Model?.Trim();
        product.Location = form.Location?.Trim();
        product.ExpirationDate = form.ExpirationDate;
        product.PresentationSize = form.PresentationSize;
        product.PresentationUnitId = form.PresentationUnitId;
        product.UpdatedAt = DateTime.Now;

        _products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _products.GetByIdWithDetailsAsync(product.Id, cancellationToken);
        return Result.Success(ToDto(saved!));
    }

    public async Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Result.Failure("El producto ya no existe.");
        }

        // Borrado lógico: el historial de InventoryMovement de este producto nunca se
        // toca (sección 22). No hay validaciones adicionales para desactivar un
        // producto — a diferencia de una categoría, un producto sin movimientos
        // futuros simplemente deja de aparecer en las listas activas.
        product.IsActive = false;
        product.UpdatedAt = DateTime.Now;

        _products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Result.Failure("El producto ya no existe.");
        }

        product.IsActive = true;
        product.UpdatedAt = DateTime.Now;

        _products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeletePermanentlyAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Result.Failure("El producto ya no existe.");
        }

        if (await _products.HasBusinessHistoryAsync(id, cancellationToken))
        {
            return Result.Failure(
                "No se puede eliminar: este producto tiene movimientos, compras, solicitudes o unidades " +
                "físicas registradas. Para conservar ese historial, desactivalo en su lugar (deja de aparecer " +
                "en las listas activas, pero nada se pierde).");
        }

        _products.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<string?> ValidateAsync(ProductFormDto form, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
        }

        if (await _products.SkuExistsAsync(form.Sku.Trim(), form.Id, cancellationToken))
        {
            return $"Ya existe un producto activo con el código \"{form.Sku.Trim()}\".";
        }

        return null;
    }

    /// <summary>
    /// Si la persona dejó el campo SKU vacío, genera uno con el formato
    /// "CAT-AAMMDD###": 3 letras de la categoría, la fecha de creación
    /// (año/mes/día, 2 dígitos cada uno) y un correlativo de 3 dígitos que
    /// reinicia cada día para esa categoría — ej. "ELE-260825001". Muchos
    /// productos de limpieza/insumos genéricos no traen un código propio del
    /// fabricante que reutilizar (a diferencia de café, azúcar, etc., que sí
    /// vienen con el suyo), así que esto evita que la persona tenga que
    /// inventar uno a mano cada vez.
    /// </summary>
    private async Task<string> ResolveSkuAsync(string providedSku, int categoryId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(providedSku))
        {
            return providedSku.Trim();
        }

        var category = await _categories.GetByIdAsync(categoryId, cancellationToken);
        var categoryCode = BuildCategoryCode(category?.Name);
        var prefix = $"{categoryCode}-{DateTime.Now:yyMMdd}";

        var sequence = await _products.CountBySkuPrefixAsync(prefix, cancellationToken) + 1;
        string candidate;
        do
        {
            candidate = $"{prefix}{sequence:D3}";
            sequence++;
        }
        // Chequeo defensivo por si el conteo no reflejara exactamente el próximo
        // número libre (ej. un producto desactivado con ese mismo prefijo que
        // CountBySkuPrefixAsync sí cuenta pero que quedó "hueco" en la secuencia
        // por otro motivo) — en el caso normal este bucle nunca itera más de una vez.
        while (await _products.SkuExistsAsync(candidate, excludeId: null, cancellationToken));

        return candidate;
    }

    /// <summary>
    /// Primeras 3 letras del nombre de la categoría, sin tildes/diacríticos y en
    /// mayúsculas (ej. "Electrónica" -&gt; "ELE"). Si el nombre tiene menos de 3
    /// letras, se completa con "X".
    /// </summary>
    private static string BuildCategoryCode(string? categoryName)
    {
        var normalized = (categoryName ?? string.Empty).Normalize(NormalizationForm.FormD);
        var lettersOnly = new string(normalized.Where(char.IsLetter).ToArray()).ToUpperInvariant();

        return lettersOnly.Length >= 3 ? lettersOnly[..3] : lettersOnly.PadRight(3, 'X');
    }

    private static ProductDto ToDto(Product product) => new(
        product.Id,
        product.Sku,
        product.Name,
        product.Category.Name,
        product.BaseUnit.Abbreviation,
        product.ProductType,
        product.MinStock,
        product.RecommendedStock,
        product.MaxStock,
        product.CurrentPrice,
        product.IsActive,
        product.TrackIndividualUnits,
        product.PresentationSize,
        product.PresentationUnit?.Abbreviation);
}
