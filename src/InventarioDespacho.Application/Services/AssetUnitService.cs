using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la gestión de unidades físicas individuales (Features 1-3 del
/// documento de código de barras/fotos/asignación). ⚠️ Este archivo debe
/// conservar el <c>using InventarioDespacho.Application.Interfaces;</c> — la
/// ausencia de esa línea ya causó errores de compilación anteriores en este
/// mismo proyecto (repetido explícitamente en el prompt de esta feature).
/// </summary>
public class AssetUnitService : IAssetUnitService
{
    private const string SequentialCodePrefix = "AST-";
    private const int SequentialCodeDigits = 6;

    /// <summary>Estados desde los que una unidad NO se puede asignar a una persona.</summary>
    private static readonly AssetStatus[] NonAssignableStatuses =
    {
        AssetStatus.Danado,
        AssetStatus.EnReparacion,
        AssetStatus.Perdido,
        AssetStatus.Descartado
    };

    private readonly IAssetUnitRepository _assetUnits;
    private readonly IProductRepository _products;
    private readonly IPersonRepository _people;
    private readonly IAssetPhotoStorage _photoStorage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AssetUnitFormDto> _validator;

    public AssetUnitService(
        IAssetUnitRepository assetUnits,
        IProductRepository products,
        IPersonRepository people,
        IAssetPhotoStorage photoStorage,
        IUnitOfWork unitOfWork,
        IValidator<AssetUnitFormDto> validator)
    {
        _assetUnits = assetUnits;
        _products = products;
        _people = people;
        _photoStorage = photoStorage;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<AssetUnitDto>> GetByProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        var units = await _assetUnits.GetByProductAsync(productId, cancellationToken);
        var product = await _products.GetByIdAsync(productId, cancellationToken);
        return units.Select(u => ToDto(u, product?.Name ?? string.Empty)).ToList();
    }

    public async Task<IReadOnlyList<AssetUnitDto>> GetAssignedToPersonAsync(int personId, CancellationToken cancellationToken = default)
    {
        var units = await _assetUnits.GetAssignedToPersonAsync(personId, cancellationToken);
        return units.Select(u => ToDto(u, u.Product.Name)).ToList();
    }

    public async Task<Result<AssetUnitDetailDto>> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdWithDetailsAsync(id, cancellationToken);
        return unit is null
            ? Result.Failure<AssetUnitDetailDto>("La unidad ya no existe.")
            : Result.Success(ToDetailDto(unit));
    }

    /// <summary>
    /// Versión para el portal de Catálogo del mismo lookup que hace
    /// GetDetailAsync pero buscando por AssetCode (lo que trae un QR
    /// escaneado) en vez de Id interno, mapeando a
    /// <see cref="AssetCatalogEntryDto"/> en vez de <see cref="AssetUnitDetailDto"/>:
    /// ese DTO expone <c>AssetUnitPhotoDto.FullPath</c> (ruta absoluta en el
    /// disco de ESTA PC) y el Id interno de la unidad — ninguno de los dos
    /// debe salir nunca por HTTP hacia un portal sin autenticación. Acá se
    /// arma un DTO separado con exactamente lo que el portal necesita
    /// mostrar, nada más.
    /// </summary>
    public async Task<Result<AssetCatalogEntryDto>> GetCatalogEntryAsync(string assetCode, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByAssetCodeWithDetailsAsync(assetCode, cancellationToken);
        if (unit is null)
        {
            return Result.Failure<AssetCatalogEntryDto>("No se encontró ningún activo con ese código.");
        }

        var photos = unit.Photos
            .OrderBy(p => p.TakenAt)
            .Select(p => new AssetCatalogPhotoDto(p.Id, p.Notes, p.TakenAt))
            .ToList();

        var history = unit.AssignmentLogs
            .OrderByDescending(l => l.AssignedAt)
            .Select(l => new AssetCatalogAssignmentDto($"{l.Person.FirstName} {l.Person.LastName}", l.AssignedAt, l.ReturnedAt))
            .ToList();

        var activeAssignment = unit.AssignmentLogs.FirstOrDefault(l => l.ReturnedAt is null);

        var entry = new AssetCatalogEntryDto(
            unit.AssetCode,
            unit.Status,
            unit.Product.Name,
            unit.Product.Brand,
            unit.Product.Model,
            unit.Notes,
            unit.AssignedPerson is null ? null : $"{unit.AssignedPerson.FirstName} {unit.AssignedPerson.LastName}",
            activeAssignment?.AssignedAt,
            photos,
            history);

        return Result.Success(entry);
    }

    /// <summary>
    /// Content-Type por extensión: cubre lo que realmente puede llegar a
    /// guardarse (el diálogo de "adjuntar foto" de AssetUnitsView filtra por
    /// imágenes comunes de cámara/celular — ver AssetUnitsImageFilterLabel).
    /// Cualquier extensión no listada cae a un genérico "aplicación binaria",
    /// que el navegador igual intenta mostrar/descargar sin romper la página.
    /// </summary>
    private static readonly Dictionary<string, string> PhotoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif",
        [".bmp"] = "image/bmp"
    };

    public async Task<Result<AssetCatalogPhotoFileDto>> GetCatalogPhotoFileAsync(int photoId, CancellationToken cancellationToken = default)
    {
        var photo = await _assetUnits.GetPhotoByIdAsync(photoId, cancellationToken);
        if (photo is null)
        {
            return Result.Failure<AssetCatalogPhotoFileDto>("La foto ya no existe.");
        }

        var fullPath = _photoStorage.GetFullPath(photo.FilePath);
        if (!File.Exists(fullPath))
        {
            // El registro en la base sigue existiendo pero el archivo físico se
            // perdió (ej. alguien lo borró a mano por fuera de la app, o se
            // movió la carpeta de datos sin las fotos) — mejor este mensaje
            // claro que dejar que File.ReadAllBytesAsync tire una excepción sin
            // manejar hasta el portal.
            return Result.Failure<AssetCatalogPhotoFileDto>("El archivo de la foto ya no está disponible.");
        }

        var content = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        var extension = Path.GetExtension(fullPath);
        var contentType = PhotoContentTypes.GetValueOrDefault(extension, "application/octet-stream");

        return Result.Success(new AssetCatalogPhotoFileDto(content, contentType));
    }

    private AssetUnitDetailDto ToDetailDto(AssetUnit unit)
    {
        var photos = unit.Photos
            .OrderBy(p => p.TakenAt)
            .Select(p => new AssetUnitPhotoDto(p.Id, p.AssetUnitId, p.FilePath, _photoStorage.GetFullPath(p.FilePath), p.Notes, p.TakenAt))
            .ToList();

        var history = unit.AssignmentLogs
            .OrderByDescending(l => l.AssignedAt)
            .Select(l => new AssetAssignmentLogDto(
                l.Id, l.AssetUnitId, l.PersonId,
                $"{l.Person.FirstName} {l.Person.LastName}",
                l.AssignedAt, l.ReturnedAt, l.Notes))
            .ToList();

        return new AssetUnitDetailDto(ToDto(unit, unit.Product.Name), photos, history);
    }

    public async Task<Result<AssetUnitDto>> CreateAsync(AssetUnitFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<AssetUnitDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var product = await _products.GetByIdAsync(form.ProductId, cancellationToken);
        if (product is null || !product.IsActive)
        {
            return Result.Failure<AssetUnitDto>("El producto seleccionado ya no está disponible.");
        }

        // Regla ya modelada en el dominio (sección "no crear un mecanismo
        // nuevo" del documento): solo tiene sentido una unidad física
        // individual para un Reutilizable con seguimiento por unidad activado.
        if (product.ProductType != ProductType.Reutilizable || !product.TrackIndividualUnits)
        {
            return Result.Failure<AssetUnitDto>(
                "Este producto no tiene activado el seguimiento por unidad individual. Marcá \"Reutilizable\" y \"Rastrear unidades individuales\" en el producto antes de crear unidades.");
        }

        string assetCode;
        if (string.IsNullOrWhiteSpace(form.AssetCode))
        {
            var nextNumber = await _assetUnits.GetMaxSequentialCodeAsync(cancellationToken) + 1;
            assetCode = $"{SequentialCodePrefix}{nextNumber.ToString().PadLeft(SequentialCodeDigits, '0')}";
        }
        else
        {
            assetCode = form.AssetCode.Trim();
            if (await _assetUnits.AssetCodeExistsAsync(assetCode, null, cancellationToken))
            {
                return Result.Failure<AssetUnitDto>($"Ya existe una unidad con el código '{assetCode}'.");
            }
        }

        var unit = new AssetUnit
        {
            ProductId = product.Id,
            AssetCode = assetCode,
            Status = AssetStatus.Disponible,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };

        await _assetUnits.AddAsync(unit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(unit, product.Name));
    }

    public async Task<Result> AssignToPersonAsync(int assetUnitId, int personId, string? notes, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdWithDetailsAsync(assetUnitId, cancellationToken);
        if (unit is null)
        {
            return Result.Failure("La unidad ya no existe.");
        }

        if (NonAssignableStatuses.Contains(unit.Status))
        {
            return Result.Failure($"No se puede asignar una unidad en estado \"{unit.Status}\".");
        }

        var person = await _people.GetByIdAsync(personId, cancellationToken);
        if (person is null || !person.IsActive)
        {
            return Result.Failure("La persona seleccionada ya no está activa.");
        }

        if (unit.AssignedPersonId == personId)
        {
            return Result.Failure($"Esta unidad ya está asignada a {person.FirstName} {person.LastName}.");
        }

        // Reasignación en un solo paso (criterio de aceptación #5 del
        // documento): si ya estaba con otra persona, se cierra ese registro de
        // historial antes de abrir el nuevo — nunca puede haber dos registros
        // activos (ReturnedAt == null) para la misma unidad a la vez.
        var activeLog = unit.AssignmentLogs.FirstOrDefault(l => l.ReturnedAt is null);
        if (activeLog is not null)
        {
            activeLog.ReturnedAt = DateTime.Now;
        }

        unit.AssignmentLogs.Add(new AssetAssignmentLog
        {
            AssetUnitId = unit.Id,
            PersonId = personId,
            AssignedAt = DateTime.Now,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        });

        unit.AssignedPersonId = personId;
        unit.Status = AssetStatus.EnUso;
        unit.UpdatedAt = DateTime.Now;

        _assetUnits.Update(unit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ReturnAsync(int assetUnitId, string? notes, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdWithDetailsAsync(assetUnitId, cancellationToken);
        if (unit is null)
        {
            return Result.Failure("La unidad ya no existe.");
        }

        if (unit.AssignedPersonId is null)
        {
            return Result.Failure("Esta unidad no está asignada a nadie actualmente.");
        }

        var activeLog = unit.AssignmentLogs.FirstOrDefault(l => l.ReturnedAt is null);
        if (activeLog is not null)
        {
            activeLog.ReturnedAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(notes))
            {
                // Se agrega a la nota existente en vez de pisarla: la nota del
                // historial puede tener contexto de cuando se asignó, y la
                // devolución suma información, no la reemplaza.
                activeLog.Notes = string.IsNullOrWhiteSpace(activeLog.Notes)
                    ? notes.Trim()
                    : $"{activeLog.Notes} | Devolución: {notes.Trim()}";
            }
        }

        unit.AssignedPersonId = null;
        // Solo vuelve a Disponible si no tenía un problema físico previo — si
        // alguien la había marcado Dañada mientras estaba en uso, devolverla no
        // debería "curarla" automáticamente. En la práctica, NonAssignableStatuses
        // ya impide llegar hasta acá con esos estados salvo que se haya marcado
        // el daño DESPUÉS de asignarla, caso que si se diera, se resuelve
        // igual: la devolución no debe reescribir un estado de daño ya registrado.
        if (!NonAssignableStatuses.Contains(unit.Status))
        {
            unit.Status = AssetStatus.Disponible;
        }

        unit.UpdatedAt = DateTime.Now;

        _assetUnits.Update(unit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<AssetUnitPhotoDto>> AddPhotoAsync(int assetUnitId, string sourceFilePath, string? notes, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdAsync(assetUnitId, cancellationToken);
        if (unit is null)
        {
            return Result.Failure<AssetUnitPhotoDto>("La unidad ya no existe.");
        }

        if (!File.Exists(sourceFilePath))
        {
            return Result.Failure<AssetUnitPhotoDto>("No se encontró el archivo seleccionado.");
        }

        string relativePath;
        try
        {
            relativePath = await _photoStorage.SaveAsync(assetUnitId, sourceFilePath, cancellationToken);
        }
        catch (IOException ex)
        {
            return Result.Failure<AssetUnitPhotoDto>($"No se pudo guardar la foto: {ex.Message}");
        }

        var photo = new AssetUnitPhoto
        {
            AssetUnitId = assetUnitId,
            FilePath = relativePath,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };

        unit.Photos.Add(photo);
        _assetUnits.Update(unit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new AssetUnitPhotoDto(photo.Id, assetUnitId, photo.FilePath, _photoStorage.GetFullPath(photo.FilePath), photo.Notes, photo.TakenAt));
    }

    public async Task<Result> RemovePhotoAsync(int photoId, CancellationToken cancellationToken = default)
    {
        var photo = await _assetUnits.GetPhotoByIdAsync(photoId, cancellationToken);
        if (photo is null)
        {
            return Result.Failure("La foto ya no existe.");
        }

        _assetUnits.RemovePhoto(photo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // El archivo físico se borra DESPUÉS de confirmar el guardado en base:
        // si SaveChangesAsync fallara, preferimos un archivo huérfano en disco
        // (inofensivo, se puede limpiar a mano) antes que un registro en la
        // base apuntando a un archivo que ya no existe.
        _photoStorage.Delete(photo.FilePath);

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int assetUnitId, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdWithDetailsAsync(assetUnitId, cancellationToken);
        if (unit is null)
        {
            return Result.Failure("La unidad ya no existe.");
        }

        if (unit.AssignedPersonId is not null)
        {
            return Result.Failure("Esta unidad está asignada a una persona — devolvela antes de eliminarla.");
        }

        // Igual que en RemovePhotoAsync: los archivos físicos se borran DESPUÉS
        // de confirmar el guardado en base (no antes), para no quedarnos sin
        // archivo si el guardado fallara. Los registros de Photos y
        // AssignmentLogs en la base se van solos con el cascade delete de EF
        // Core sobre AssetUnit; solo los archivos físicos hay que borrarlos
        // nosotros a mano.
        var photoPaths = unit.Photos.Select(p => p.FilePath).ToList();

        _assetUnits.Remove(unit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var path in photoPaths)
        {
            _photoStorage.Delete(path);
        }

        return Result.Success();
    }

    private static AssetUnitDto ToDto(AssetUnit unit, string productName) => new(
        unit.Id,
        unit.ProductId,
        productName,
        unit.AssetCode,
        unit.Status,
        unit.AssignedPersonId,
        unit.AssignedPerson is null ? null : $"{unit.AssignedPerson.FirstName} {unit.AssignedPerson.LastName}",
        unit.Notes,
        unit.UpdatedAt,
        unit.Photos.Count);
}
