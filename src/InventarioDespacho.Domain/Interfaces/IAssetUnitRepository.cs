using InventarioDespacho.Domain.Entities;

namespace InventarioDespacho.Domain.Interfaces;

public interface IAssetUnitRepository : IRepository<AssetUnit>
{
    /// <summary>Unidades de un producto, con Product y AssignedPerson cargados — para la lista de "unidades de este producto".</summary>
    Task<IReadOnlyList<AssetUnit>> GetByProductAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>Unidades actualmente asignadas a una persona (Status = EnUso), con Product cargado — para la ficha "equipos de X".</summary>
    Task<IReadOnlyList<AssetUnit>> GetAssignedToPersonAsync(int personId, CancellationToken cancellationToken = default);

    /// <summary>Detalle completo de una unidad: Product, AssignedPerson, Photos y AssignmentLogs.Person — para la pantalla de detalle.</summary>
    Task<AssetUnit?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual que <see cref="GetByIdWithDetailsAsync"/> pero buscando por
    /// AssetCode en vez de Id interno — es lo que trae un QR/código de barras
    /// escaneado (ver BarcodeGenerator), que nunca conoce el Id de base de
    /// datos. Usado por el portal de Catálogo (solo lectura, sin login) al
    /// abrir la unidad exacta que fue escaneada.
    /// </summary>
    Task<AssetUnit?> GetByAssetCodeWithDetailsAsync(string assetCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// True si ya existe una unidad con ese código. Global, NO por producto: un
    /// código de barras/QR se escanea sin contexto de a qué producto pertenece
    /// — si dos unidades de productos distintos pudieran compartir código, un
    /// escaneo físico sería ambiguo. (Ver también el índice único en
    /// AssetUnitConfiguration, corregido en la misma línea que esta validación.)
    /// </summary>
    Task<bool> AssetCodeExistsAsync(string assetCode, int? excludeId = null, CancellationToken cancellationToken = default);

    /// <summary>El AssetCode numérico más alto ya usado con el prefijo "AST-", para generar el siguiente código secuencial.</summary>
    Task<int> GetMaxSequentialCodeAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca una foto por su Id — encapsula el acceso a AssetUnitPhotos acá, para que Application nunca toque el DbContext directamente.</summary>
    Task<AssetUnitPhoto?> GetPhotoByIdAsync(int photoId, CancellationToken cancellationToken = default);

    /// <summary>Elimina el registro de la foto (el archivo físico lo borra IAssetPhotoStorage, no esta capa).</summary>
    void RemovePhoto(AssetUnitPhoto photo);

    /// <summary>Detach the failed custody graph so it cannot be accidentally persisted by a later operation.</summary>
    void DetachCustodyGraph(int assetUnitId);
}
