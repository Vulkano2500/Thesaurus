namespace InventarioDespacho.Domain.Enums;

/// <summary>
/// Todo el stock del sistema se deriva de la suma/resta de estos tipos sobre
/// InventoryMovement (sección 8 del documento de arquitectura).
/// Entrada, Devolución y AjustePositivo suman stock; el resto resta.
/// </summary>
public enum MovementType
{
    Entrada,
    Consumo,
    Perdida,
    AjustePositivo,
    AjusteNegativo,
    Devolucion,
    Descarte
}

/// <summary>
/// Distingue si a un producto se le mide consumo (Consumible) o se le controla
/// estado/disponibilidad (Reutilizable) — sección 7 del documento de arquitectura.
/// </summary>
public enum ProductType
{
    Consumible,
    Reutilizable
}

/// <summary>
/// Estados posibles de una unidad física individual de un producto reutilizable
/// con seguimiento por unidad (AssetUnit) — sección 7.
/// </summary>
public enum AssetStatus
{
    Disponible,
    EnUso,
    Danado,
    EnReparacion,
    Perdido,
    Descartado
}

/// <summary>
/// Tipos de alerta que puede generar el sistema — sección 16.
/// </summary>
public enum AlertType
{
    StockBajo,
    Agotado,
    ProximoAgotamiento,
    ConsumoAnormal,
    SinMovimiento,
    ProximoVencimiento
}

/// <summary>
/// Clasificación visual del stock actual de un producto frente a su stock mínimo
/// (sección 19 del documento de arquitectura: "Normal, Bajo, Crítico, Agotado").
/// Por ahora solo se implementan tres niveles — "Crítico" como nivel intermedio
/// queda pendiente de la sección 24 (umbrales de alerta configurables), ya que
/// definirlo hoy exigiría inventar un porcentaje arbitrario no especificado en
/// el documento de arquitectura.
/// </summary>
public enum StockStatus
{
    Normal,
    Bajo,
    Agotado
}

/// <summary>
/// Origen de un registro en el historial de precios de un producto.
/// </summary>
public enum PriceSource
{
    Compra,
    EdicionManual
}

/// <summary>
/// Estado de una solicitud de suministro creada desde el portal web de red local
/// (ver documento de implementación del portal). Flujo lineal simple: Pendiente
/// es el único estado de entrada; Aprobada/Rechazada son finales desde el punto
/// de vista de la decisión, y Entregada es un estado manual opcional para cuando
/// alguien retira físicamente lo aprobado (no se infiere automáticamente de
/// ningún movimiento — el documento no especifica esa regla y no correspondía
/// inventarla).
/// </summary>
public enum SupplyRequestStatus
{
    Pendiente,
    Aprobada,
    Rechazada,
    Entregada
}
