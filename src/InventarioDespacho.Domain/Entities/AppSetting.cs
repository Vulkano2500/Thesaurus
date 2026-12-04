namespace InventarioDespacho.Domain.Entities;

/// <summary>
/// Configuración general de la aplicación en formato clave-valor (sección 24 del
/// documento de arquitectura: nombre del despacho, umbrales de alerta, período de
/// predicción, frecuencia de backups...). La clave primaria es el propio nombre
/// de la configuración, por eso no implementa IEntity.
/// </summary>
public class AppSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public string? Description { get; set; }
}
