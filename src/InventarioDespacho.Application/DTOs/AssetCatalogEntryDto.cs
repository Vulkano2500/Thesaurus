using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Todo lo que muestra el portal de Catálogo (solo lectura, sin login) para un
/// activo: qué es, de qué modelo, a quién está asignado, desde cuándo, y sus
/// fotos de estado. Deliberadamente separado de <see cref="AssetUnitDto"/> (que
/// ya se usa en toda la pantalla de escritorio AssetUnitsView) en vez de
/// agregarle campos a ese — así ninguna vista/binding existente se ve afectada
/// por esta nueva necesidad puntual del portal, que pide un par de datos del
/// producto (Brand, Model) que la app de escritorio hoy no necesita mostrar.
/// </summary>
public record AssetCatalogEntryDto(
    string AssetCode,
    AssetStatus Status,
    string ProductName,
    string? ProductBrand,
    string? ProductModel,
    string? Notes,
    string? AssignedPersonName,
    DateTime? AssignedAt,
    IReadOnlyList<AssetCatalogPhotoDto> Photos,
    IReadOnlyList<AssetCatalogAssignmentDto> AssignmentHistory);

/// <summary>Una foto de estado para el portal — expone el Id (para el endpoint que sirve la imagen) pero nunca la ruta física del disco.</summary>
public record AssetCatalogPhotoDto(int Id, string? Notes, DateTime TakenAt);

/// <summary>
/// Bytes crudos de una foto + su tipo de contenido, para que el endpoint del
/// portal la sirva sin necesitar saber nada de rutas de disco (esa lógica
/// queda encapsulada en AssetUnitService/IAssetPhotoStorage, igual que el
/// resto del acceso a fotos).
/// </summary>
public record AssetCatalogPhotoFileDto(byte[] Content, string ContentType);

/// <summary>Una entrada de historial de asignación para el portal.</summary>
public record AssetCatalogAssignmentDto(string PersonName, DateTime AssignedAt, DateTime? ReturnedAt);
