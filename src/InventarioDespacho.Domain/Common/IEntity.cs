namespace InventarioDespacho.Domain.Common;

/// <summary>
/// Marca las entidades que usan un identificador entero autoincremental como
/// clave primaria, para que <see cref="Interfaces.IRepository{T}"/> pueda operar
/// de forma genérica sobre ellas. Entidades con otro tipo de clave (ej. AppSetting,
/// cuya clave es su propio nombre) no la implementan y se manejan aparte.
/// </summary>
public interface IEntity
{
    int Id { get; set; }
}
