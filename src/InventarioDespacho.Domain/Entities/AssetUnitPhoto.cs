using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Foto de estado de una unidad física (Feature 2 del documento de código de
/// barras/fotos/asignación). Deja constancia visual de cómo estaba el equipo en
/// un momento dado (ej. "rayón en la tapa, recibido así") — útil tanto al
/// recibir el equipo como al devolverlo, para dirimir de quién era un daño.
///
/// La imagen en sí NO se guarda en la base de datos (nada de <c>byte[]</c> acá):
/// vive como archivo en disco bajo
/// <c>%AppData%\InventarioDespacho\asset-photos\{AssetUnitId}\</c>, igual que
/// los logs y los backups. Guardar binarios grandes en SQLite infla
/// innecesariamente <c>inventario.db</c> y degrada el rendimiento de cualquier
/// consulta que toque esta tabla, incluso si esa consulta no pidió la imagen.
/// </summary>
public class AssetUnitPhoto : IEntity
{
    public int Id { get; set; }

    public int AssetUnitId { get; set; }
    public AssetUnit AssetUnit { get; set; } = null!;

    /// <summary>
    /// Ruta RELATIVA a la carpeta de fotos (ej. "3\\20260823-143210.jpg"), no
    /// absoluta: si algún día se mueve la carpeta de datos de la app (backup
    /// restaurado en otra PC, perfil de Windows distinto), una ruta absoluta
    /// quedaría rota; la relativa se resuelve siempre contra
    /// AssetPhotoStorage.PhotosDirectory en el momento de mostrarla.
    /// </summary>
    public required string FilePath { get; set; }

    public int? AssignmentLogId { get; set; }
    public AssetAssignmentLog? AssignmentLog { get; set; }
    // Null for ordinary photos, false for delivery, true for return.
    public bool? IsReturnEvidence { get; set; }
    public string? Notes { get; set; }
    public DateTime TakenAt { get; set; } = DateTime.Now;
}
