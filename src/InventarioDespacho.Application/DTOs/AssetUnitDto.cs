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
public record AssetUnitPhotoDto(int Id, int AssetUnitId, string FilePath, string FullPath, string? Notes, DateTime TakenAt);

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
    IReadOnlyList<AssetAssignmentLogDto> AssignmentHistory);
