using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.Application.DTOs;

public record ProductUnitDto(int Id, string Name, string Abbreviation);

/// <summary>DTO de lectura, para la grilla de productos.</summary>
public record ProductDto(
    int Id,
    string Sku,
    string Name,
    string CategoryName,
    string UnitAbbreviation,
    ProductType ProductType,
    decimal MinStock,
    decimal RecommendedStock,
    decimal MaxStock,
    decimal CurrentPrice,
    bool IsActive,
    // Agregado junto con Features de código de barras/fotos/asignación: la UI de
    // AssetUnits necesita saber qué productos aceptan unidades individuales sin
    // tener que volver a consultar Product directamente. Al final del record
    // (no intercalado) para no romper ninguna construcción posicional existente.
    bool TrackIndividualUnits,
    // Presentación comercial (ej. "café — paquete de 250 g"), puramente
    // descriptiva — ver el comentario en Domain.Entities.Product. Ambos son
    // null si el producto no tiene presentación definida. Igual que arriba,
    // van al final para no romper construcciones posicionales existentes.
    decimal? PresentationSize,
    string? PresentationUnitAbbreviation);

/// <summary>DTO de escritura, usado tanto para crear como para editar un producto.</summary>
public record ProductFormDto(
    int? Id,
    string Sku,
    string Name,
    string? Description,
    int CategoryId,
    int BaseUnitId,
    ProductType ProductType,
    bool TrackIndividualUnits,
    decimal MinStock,
    decimal RecommendedStock,
    decimal MaxStock,
    decimal CurrentPrice,
    string? Brand,
    string? Model,
    string? Location,
    DateTime? ExpirationDate,
    // Al final, mismo motivo que en ProductDto — ver el comentario ahí.
    decimal? PresentationSize,
    int? PresentationUnitId);
