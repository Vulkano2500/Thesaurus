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
            .Where(p => p.AssignmentLogId == null)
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
        if (photo is null || photo.AssignmentLogId is not null)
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
            .Select(p => new AssetUnitPhotoDto(p.Id, p.AssetUnitId, p.FilePath, _photoStorage.GetFullPath(p.FilePath), p.Notes, p.TakenAt, p.AssignmentLogId, p.IsReturnEvidence))
            .ToList();

        var history = unit.AssignmentLogs
            .OrderByDescending(l => l.AssignedAt)
            .Select(l => new AssetAssignmentLogDto(
                l.Id, l.AssetUnitId, l.PersonId,
                l.CustodianName ?? (l.Person is null ? "Responsável não identificado" : $"{l.Person.FirstName} {l.Person.LastName}"),
                l.AssignedAt, l.ReturnedAt, l.Notes))
            .ToList();

        var timeline = new List<AssetTimelineItemDto>();
        foreach (var log in unit.AssignmentLogs.OrderByDescending(l => l.AssignedAt).ThenByDescending(l => l.Id))
        {
            var name = log.CustodianName ?? (log.Person is null ? "Responsável não identificado" : $"{log.Person.FirstName} {log.Person.LastName}");
            timeline.Add(new(log.AssignedAt, "Entrega em custódia", name, log.DeliveryCondition, log.Notes,
                photos.Where(p => p.AssignmentLogId == log.Id && p.IsReturnEvidence == false).ToList()));
            if (log.ReturnedAt is DateTime returnedAt)
                timeline.Add(new(returnedAt, "Devolução de custódia", name, log.ReturnCondition, log.ReturnNotes,
                    photos.Where(p => p.AssignmentLogId == log.Id && p.IsReturnEvidence == true).ToList()));
        }
        if (unit.RegisteredAt is DateTime registeredAt)
            timeline.Add(new(registeredAt, "Cadastro patrimonial", null, null, null, Array.Empty<AssetUnitPhotoDto>()));
        if (unit.RetiredAt is DateTime retiredAt)
            timeline.Add(new(retiredAt, "Baixa patrimonial", null, null, null, Array.Empty<AssetUnitPhotoDto>()));
        return new AssetUnitDetailDto(ToDto(unit, unit.Product.Name),
            photos.Where(p => p.AssignmentLogId == null).ToList(), history,
            timeline.OrderByDescending(e => e.OccurredAt).ThenBy(e => e.Title == "Entrega em custódia" ? 0 : 1).ToList());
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
            RegisteredAt = DateTime.Now,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };

        await _assetUnits.AddAsync(unit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(ToDto(unit, product.Name));
    }

    public async Task<Result> AssignToPersonAsync(int assetUnitId, int personId, string? notes, CustodyEvidenceDto? delivery = null, CustodyEvidenceDto? previousReturn = null, CancellationToken cancellationToken = default)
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

        var activeLogs = unit.AssignmentLogs.Where(l => l.ReturnedAt is null).ToList();
        var activeLog = activeLogs.FirstOrDefault();
        if (activeLogs.Count > 1 || activeLog?.PersonId != unit.AssignedPersonId)
            return Result.Failure("A custódia atual possui um histórico inconsistente. Verifique o registro antes de transferir.");
        if (!ValidEvidence(delivery) || (activeLog is not null && !ValidEvidence(previousReturn)))
            return Result.Failure("Informe a condição física e anexe fotos para cada entrega e devolução.");
        if (activeLog is not null && delivery!.PhotoPaths.Select(Path.GetFullPath)
            .Intersect(previousReturn!.PhotoPaths.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase).Any())
            return Result.Failure("Selecione fotografias distintas para a devolução e para a nova entrega.");

        var now = DateTime.Now;
        var newLog = new AssetAssignmentLog
        {
            AssetUnitId = unit.Id, PersonId = personId, AssignedAt = now,
            CustodianName = $"{person.FirstName} {person.LastName}",
            Notes = notes?.Trim(), DeliveryCondition = delivery!.Condition.Trim()
        };
        var staged = new List<AssetUnitPhoto>();
        try
        {
            if (activeLog is not null)
                await StageEvidenceAsync(unit.Id, activeLog, previousReturn!, true, now, staged, cancellationToken);
            await StageEvidenceAsync(unit.Id, newLog, delivery!, false, now, staged, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            CleanupEvidence(staged);
            return Result.Failure("Não foi possível copiar as fotografias. Nenhuma custódia foi alterada.");
        }
        catch { CleanupEvidence(staged); throw; }
        var oldPerson = unit.AssignedPersonId;
        var oldStatus = unit.Status;
        var oldUpdated = unit.UpdatedAt;
        var oldReturn = activeLog?.ReturnCondition;
        if (activeLog is not null)
        {
            activeLog.ReturnedAt = now;
            activeLog.ReturnCondition = previousReturn!.Condition.Trim();
        }
        unit.AssignmentLogs.Add(newLog);
        foreach (var photo in staged) unit.Photos.Add(photo);
        unit.AssignedPersonId = personId;
        unit.Status = AssetStatus.EnUso;
        unit.UpdatedAt = now;
        try
        {
            _assetUnits.Update(unit);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Keep copied files on uncertain commit; never leave a committed row without its file.
            _assetUnits.DetachCustodyGraph(unit.Id);
            foreach (var photo in staged) unit.Photos.Remove(photo);
            unit.AssignmentLogs.Remove(newLog);
            if (activeLog is not null) { activeLog.ReturnedAt = null; activeLog.ReturnCondition = oldReturn; }
            unit.AssignedPersonId = oldPerson; unit.Status = oldStatus; unit.UpdatedAt = oldUpdated;
            throw;
        }
        return Result.Success();
    }

    private static bool ValidEvidence(CustodyEvidenceDto? evidence) =>
        evidence is not null && !string.IsNullOrWhiteSpace(evidence.Condition) &&
        evidence.PhotoPaths.Count > 0 && evidence.PhotoPaths.All(IsImageFile);

    // The desktop dialog also decodes the image. Check the file signature here
    // so other callers cannot confirm a custody with a renamed text file.
    private static bool IsImageFile(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            var bytes = reader.ReadBytes(8);
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff,
                ".png" => bytes.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                ".bmp" => bytes.Length >= 2 && bytes[0] == 0x42 && bytes[1] == 0x4d,
                _ => false
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    private async Task StageEvidenceAsync(int assetId, AssetAssignmentLog log, CustodyEvidenceDto evidence,
        bool isReturn, DateTime now, List<AssetUnitPhoto> staged, CancellationToken cancellationToken)
    {
        foreach (var source in evidence.PhotoPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = await _photoStorage.SaveAsync(assetId, source, cancellationToken);
            staged.Add(new AssetUnitPhoto { AssetUnitId = assetId, AssignmentLog = log, AssignmentLogId = log.Id > 0 ? log.Id : null,
                IsReturnEvidence = isReturn, FilePath = path, TakenAt = now });
        }
    }

    private void CleanupEvidence(IEnumerable<AssetUnitPhoto> photos)
    {
        foreach (var photo in photos)
        {
            try { _photoStorage.Delete(photo.FilePath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    public async Task<Result> ReturnAsync(int assetUnitId, string? notes, CustodyEvidenceDto? evidence = null, CancellationToken cancellationToken = default)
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

        var activeLogs = unit.AssignmentLogs.Where(l => l.ReturnedAt is null).ToList();
        var activeLog = activeLogs.FirstOrDefault();
        if (activeLogs.Count != 1 || activeLog is null || activeLog.PersonId != unit.AssignedPersonId)
            return Result.Failure("A custódia atual possui um histórico inconsistente. Verifique o registro antes da devolução.");
        if (!ValidEvidence(evidence))
            return Result.Failure("Informe a condição física e anexe fotos da devolução.");
        var now = DateTime.Now;
        var staged = new List<AssetUnitPhoto>();
        try { await StageEvidenceAsync(unit.Id, activeLog, evidence!, true, now, staged, cancellationToken); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            CleanupEvidence(staged);
            return Result.Failure("Não foi possível copiar as fotografias. Nenhuma custódia foi alterada.");
        }
        catch { CleanupEvidence(staged); throw; }
        var oldPerson = unit.AssignedPersonId;
        var oldStatus = unit.Status;
        var oldUpdated = unit.UpdatedAt;
        var oldCondition = activeLog.ReturnCondition;
        var oldNotes = activeLog.ReturnNotes;
        activeLog.ReturnedAt = now;
        activeLog.ReturnCondition = evidence!.Condition.Trim();
        activeLog.ReturnNotes = notes?.Trim();
        foreach (var photo in staged) unit.Photos.Add(photo);
        unit.AssignedPersonId = null;
        if (!NonAssignableStatuses.Contains(unit.Status)) unit.Status = AssetStatus.Disponible;
        unit.UpdatedAt = now;
        try
        {
            _assetUnits.Update(unit);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            _assetUnits.DetachCustodyGraph(unit.Id);
            foreach (var photo in staged) unit.Photos.Remove(photo);
            activeLog.ReturnedAt = null; activeLog.ReturnCondition = oldCondition; activeLog.ReturnNotes = oldNotes;
            unit.AssignedPersonId = oldPerson; unit.Status = oldStatus; unit.UpdatedAt = oldUpdated;
            throw;
        }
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

        if (photo.AssignmentLogId is not null)
            return Result.Failure("As evidências de custódia confirmadas não podem ser excluídas.");
        _assetUnits.RemovePhoto(photo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // El archivo físico se borra DESPUÉS de confirmar el guardado en base:
        // si SaveChangesAsync fallara, preferimos un archivo huérfano en disco
        // (inofensivo, se puede limpiar a mano) antes que un registro en la
        // base apuntando a un archivo que ya no existe.
        _photoStorage.Delete(photo.FilePath);

        return Result.Success();
    }

    public async Task<Result> RetireAsync(int assetUnitId, CancellationToken cancellationToken = default)
    {
        var unit = await _assetUnits.GetByIdWithDetailsAsync(assetUnitId, cancellationToken);
        if (unit is null) return Result.Failure("O ativo não existe.");
        if (unit.AssignedPersonId is not null || unit.AssignmentLogs.Any(l => l.ReturnedAt is null))
            return Result.Failure("Devolva o ativo antes de registrar a baixa.");
        if (unit.Status == AssetStatus.Descartado) return Result.Failure("O ativo já está baixado.");
        unit.Status = AssetStatus.Descartado;
        unit.RetiredAt = unit.UpdatedAt = DateTime.Now;
        try
        {
            _assetUnits.Update(unit);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch { _assetUnits.DetachCustodyGraph(unit.Id); throw; }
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

        // Custody and retirement history must be retained. Only a unit without
        // such history can be removed to correct an erroneous registration.
        if (unit.AssignmentLogs.Count > 0 || unit.RetiredAt is not null || unit.Photos.Any(p => p.AssignmentLogId is not null))
            return Result.Failure("O ativo possui histórico. Registre a baixa patrimonial em vez de excluí-lo.");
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
