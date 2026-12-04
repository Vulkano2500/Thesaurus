using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Casos de uso de las unidades físicas individuales (Features 1-3 del
/// documento de código de barras/fotos/asignación): crear con código único,
/// adjuntar fotos de estado, y asignar/devolver con historial de trazabilidad.
/// La generación de la IMAGEN de código de barras/QR en sí no vive acá — es un
/// detalle de presentación/impresión (ver comentario en
/// InventarioDespacho.WPF/Views/Services/BarcodeGenerator.cs); este servicio
/// solo garantiza que el AssetCode (el texto codificado) sea válido y único.
/// </summary>
public interface IAssetUnitService
{
    Task<IReadOnlyList<AssetUnitDto>> GetByProductAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>Equipos actualmente asignados a una persona — para la sección "Equipos asignados" de su ficha.</summary>
    Task<IReadOnlyList<AssetUnitDto>> GetAssignedToPersonAsync(int personId, CancellationToken cancellationToken = default);

    Task<Result<AssetUnitDetailDto>> GetDetailAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Versión de solo-lectura y a prueba de exposición pública de
    /// <see cref="GetDetailAsync"/>, usada por el portal de Catálogo — busca
    /// por AssetCode (lo que trae un QR escaneado) en vez de Id interno, y
    /// devuelve un DTO separado (<see cref="AssetCatalogEntryDto"/>) que nunca
    /// incluye rutas de disco ni Ids internos.
    /// </summary>
    Task<Result<AssetCatalogEntryDto>> GetCatalogEntryAsync(string assetCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bytes crudos de una foto de estado, para que el portal de Catálogo la
    /// sirva como imagen — ver <see cref="AssetCatalogPhotoFileDto"/> sobre
    /// por qué esto nunca expone una ruta de disco al portal.
    /// </summary>
    Task<Result<AssetCatalogPhotoFileDto>> GetCatalogPhotoFileAsync(int photoId, CancellationToken cancellationToken = default);

    /// <summary>Crea la unidad. Falla si el producto no es Reutilizable con TrackIndividualUnits, o si el código indicado ya existe.</summary>
    Task<Result<AssetUnitDto>> CreateAsync(AssetUnitFormDto form, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna la unidad a una persona. Si ya estaba asignada a OTRA persona,
    /// reasigna en un solo paso: cierra el registro de historial activo y abre
    /// uno nuevo (ver Feature 3 — criterio de aceptación #5 del documento).
    /// Falla si la unidad no está en un estado asignable (Dañada, Perdida,
    /// Descartada, En reparación).
    /// </summary>
    Task<Result> AssignToPersonAsync(int assetUnitId, int personId, string? notes, CustodyEvidenceDto? delivery = null, CustodyEvidenceDto? previousReturn = null, CancellationToken cancellationToken = default);

    /// <summary>Devuelve la unidad: cierra el registro de historial activo y la deja Disponible.</summary>
    Task<Result> ReturnAsync(int assetUnitId, string? notes, CustodyEvidenceDto? evidence = null, CancellationToken cancellationToken = default);

    /// <summary>Adjunta una foto de estado, copiando el archivo de origen al almacenamiento de la app (ver IAssetPhotoStorage).</summary>
    Task<Result<AssetUnitPhotoDto>> AddPhotoAsync(int assetUnitId, string sourceFilePath, string? notes, CancellationToken cancellationToken = default);

    /// <summary>Quita una foto (registro + archivo físico).</summary>
    Task<Result> RemovePhotoAsync(int photoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// A baixa preserva o ativo, histórico e fotos. A exclusão definitiva é
    /// reservada a registros sem histórico de custódia ou baixa.
    /// </summary>
    Task<Result> RetireAsync(int assetUnitId, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(int assetUnitId, CancellationToken cancellationToken = default);
}
