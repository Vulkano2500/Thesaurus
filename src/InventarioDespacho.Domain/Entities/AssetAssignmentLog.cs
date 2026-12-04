using InventarioDespacho.Domain.Common;

namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Registro de auditoría de una asignación de <see cref="AssetUnit"/> a
/// <see cref="Person"/> (Feature 3 del documento de código de barras/fotos/
/// asignación). <see cref="AssetUnit.AssignedPersonId"/> solo representa el
/// estado ACTUAL ("quién lo tiene ahora"); esta tabla es la que responde "quién
/// lo tuvo antes y cuándo" — mismo espíritu que <see cref="InventoryMovement"/>
/// para los consumibles o <see cref="AlertLog"/> para las alertas: un estado
/// mutable en la entidad principal para consultas rápidas, y una tabla de
/// eventos inmutable al lado para la trazabilidad.
/// </summary>
public class AssetAssignmentLog : IEntity
{
    public int Id { get; set; }

    public int AssetUnitId { get; set; }
    public AssetUnit AssetUnit { get; set; } = null!;

    public int PersonId { get; set; }
    public Person Person { get; set; } = null!;

    public DateTime AssignedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Null mientras la asignación sigue activa (equivale a que
    /// <see cref="AssetUnit.AssignedPersonId"/> == <see cref="PersonId"/> ahora
    /// mismo). Se completa al devolver el equipo o al reasignarlo a otra
    /// persona — un registro nunca se borra ni se sobrescribe, solo se cierra.
    /// </summary>
    public DateTime? ReturnedAt { get; set; }

    public string? Notes { get; set; }
    // Nullable for legacy records. Never infer missing historical evidence.
    public string? CustodianName { get; set; }
    public string? DeliveryCondition { get; set; }
    public string? ReturnCondition { get; set; }
    public string? ReturnNotes { get; set; }
}
