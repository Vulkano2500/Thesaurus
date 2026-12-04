using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

/// <summary>DTO de lectura de una unidad física, para listas (unidades de un producto, equipos de una persona).</summary>
public record AssetUnitDto(
    int Id,
    int ProductId,
    string ProductName,
    string AssetCode,
    AssetStatus Status,
    int? AssignedPersonId,
    string? AssignedPersonName,
    string? Notes,
    DateTime UpdatedAt,
    int PhotoCount);

/// <summary>
/// Formulario de creación. AssetCode es opcional: si se omite,
/// AssetUnitService genera el siguiente código secuencial (AST-000123); si se
/// completa, se valida que sea único en todo el sistema (ver comentario en
/// IAssetUnitRepository.AssetCodeExistsAsync sobre por qué es global).
/// </summary>
public record AssetUnitFormDto(int ProductId, string? AssetCode, string? Notes);

/// <summary>DTO de lectura de una foto de estado.</summary>
public record AssetUnitPhotoDto(int Id, int AssetUnitId, string FilePath, string FullPath, string? Notes, DateTime TakenAt,
    int? AssignmentLogId = null, bool? IsReturnEvidence = null)
{
    public bool CanRemove => AssignmentLogId is null;
}

public record CustodyEvidenceDto(string Condition, IReadOnlyList<string> PhotoPaths);

public record AssetTimelineItemDto(DateTime OccurredAt, string Title, string? PersonName,
    string? Condition, string? Notes, IReadOnlyList<AssetUnitPhotoDto> Photos)
{
    public string? ConditionText => PersonName is null ? null : string.IsNullOrWhiteSpace(Condition) ? "Condição não registrada" : Condition;
    public string? EvidenceStatus => PersonName is not null && Photos.Count == 0 ? "Sem evidências fotográficas registradas neste evento." : null;
}

/// <summary>DTO de lectura de una entrada del historial de asignación.</summary>
public record AssetAssignmentLogDto(
    int Id,
    int AssetUnitId,
    int PersonId,
    string PersonName,
    DateTime AssignedAt,
    DateTime? ReturnedAt,
    string? Notes)
{
    public bool IsActive => ReturnedAt is null;
}

/// <summary>Detalle completo de una unidad para la pantalla de ficha: datos + fotos + historial de asignación.</summary>
public record AssetUnitDetailDto(
    AssetUnitDto AssetUnit,
    IReadOnlyList<AssetUnitPhotoDto> Photos,
    IReadOnlyList<AssetAssignmentLogDto> AssignmentHistory,
    IReadOnlyList<AssetTimelineItemDto> Timeline);
