using FluentValidation;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>
/// Implementa la sección 11 del documento de arquitectura: una compra genera
/// automáticamente una entrada de inventario por cada línea. También actualiza
/// el precio actual del producto y agrega un registro a su historial de precios
/// (decisión de la sección C: ProductPriceHistory se alimenta desde aquí).
///
/// A diferencia de Consumo (Fase 5), aquí SÍ existe un encabezado real
/// (Purchase) porque una compra es un documento con su propia identidad —
/// número de factura, proveedor, total — no una simple correlación visual.
/// Por eso se necesita IUnitOfWork.ExecuteInTransactionAsync: la compra y sus
/// líneas deben guardarse primero (para obtener sus Id) antes de poder crear los
/// movimientos que las referencian, y todo debe confirmarse junto o revertirse
/// junto si algo falla a mitad de camino.
/// </summary>
public class PurchaseService : IPurchaseService
{
    private readonly IPurchaseRepository _purchases;
    private readonly IProductRepository _products;
    private readonly IInventoryMovementRepository _movements;
    private readonly IProductPriceHistoryRepository _priceHistory;
    private readonly ISupplierRepository _suppliers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<PurchaseFormDto> _validator;

    public PurchaseService(
        IPurchaseRepository purchases,
        IProductRepository products,
        IInventoryMovementRepository movements,
        IProductPriceHistoryRepository priceHistory,
        ISupplierRepository suppliers,
        IUnitOfWork unitOfWork,
        IValidator<PurchaseFormDto> validator)
    {
        _purchases = purchases;
        _products = products;
        _movements = movements;
        _priceHistory = priceHistory;
        _suppliers = suppliers;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<Result<PurchaseDto>> RegisterAsync(PurchaseFormDto form, CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(form, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<PurchaseDto>(string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage)));
        }

        var supplier = await _suppliers.GetByIdAsync(form.SupplierId, cancellationToken);
        if (supplier is null || !supplier.IsActive)
        {
            return Result.Failure<PurchaseDto>("El proveedor seleccionado ya no está activo.");
        }

        // Se cargan y validan todos los productos ANTES de abrir la transacción,
        // para poder devolver un error comprensible sin dejar nada a medio guardar.
        var products = new Dictionary<int, Product>();
        foreach (var line in form.Lines)
        {
            var product = await _products.GetByIdWithDetailsAsync(line.ProductId, cancellationToken);
            if (product is null)
            {
                return Result.Failure<PurchaseDto>("Uno de los productos de la compra ya no existe.");
            }

            if (!product.IsActive)
            {
                return Result.Failure<PurchaseDto>($"No es posible comprar \"{product.Name}\": el producto está inactivo.");
            }

            products[line.ProductId] = product;
        }

        var purchase = new Purchase
        {
            SupplierId = supplier.Id,
            Date = form.Date,
            InvoiceNumber = string.IsNullOrWhiteSpace(form.InvoiceNumber) ? null : form.InvoiceNumber.Trim(),
            ResponsiblePersonId = form.ResponsiblePersonId,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };

        decimal total = 0;
        foreach (var line in form.Lines)
        {
            var product = products[line.ProductId];
            var lineTotal = line.Quantity * line.UnitPrice;
            total += lineTotal;

            purchase.Lines.Add(new PurchaseLine
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                UnitId = product.BaseUnitId, // Decisión #5: siempre la unidad base del producto.
                UnitPrice = line.UnitPrice,
                LineTotal = lineTotal
            });
        }
        purchase.TotalAmount = total;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            // Primer SaveChanges: persiste la compra y sus líneas para obtener sus Id,
            // necesarios para que cada InventoryMovement referencie su PurchaseLineId.
            await _purchases.AddAsync(purchase, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            foreach (var line in purchase.Lines)
            {
                var product = products[line.ProductId];

                await _movements.AddAsync(new InventoryMovement
                {
                    ProductId = product.Id,
                    MovementType = MovementType.Entrada,
                    Quantity = line.Quantity,
                    UnitId = line.UnitId,
                    Date = purchase.Date,
                    ResponsiblePersonId = purchase.ResponsiblePersonId,
                    Reason = "Compra",
                    Notes = purchase.InvoiceNumber is null ? null : $"Factura/pedido {purchase.InvoiceNumber}",
                    PurchaseLineId = line.Id
                }, ct);

                // Actualiza el precio actual del producto y deja constancia en su
                // historial (sección 6 y C del documento de arquitectura).
                product.CurrentPrice = line.UnitPrice;
                product.UpdatedAt = DateTime.Now;
                _products.Update(product);

                await _priceHistory.AddAsync(new ProductPriceHistory
                {
                    ProductId = product.Id,
                    Price = line.UnitPrice,
                    EffectiveDate = purchase.Date,
                    Source = PriceSource.Compra
                }, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return Result.Success(ToDto(purchase, supplier.Name, products));
    }

    public async Task<IReadOnlyList<PurchaseDto>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        var purchases = await _purchases.GetRecentAsync(count, cancellationToken);

        return purchases.Select(p => new PurchaseDto(
            p.Id,
            p.Date,
            p.Supplier.Name,
            p.InvoiceNumber,
            p.ResponsiblePerson is null ? null : $"{p.ResponsiblePerson.FirstName} {p.ResponsiblePerson.LastName}",
            p.TotalAmount,
            p.Lines.Select(l => new PurchaseLineDto(
                l.ProductId,
                l.Product.Name,
                l.Quantity,
                l.Unit.Abbreviation,
                l.UnitPrice,
                l.LineTotal)).ToList())).ToList();
    }

    private static PurchaseDto ToDto(Purchase purchase, string supplierName, IReadOnlyDictionary<int, Product> products) => new(
        purchase.Id,
        purchase.Date,
        supplierName,
        purchase.InvoiceNumber,
        null,
        purchase.TotalAmount,
        purchase.Lines.Select(l => new PurchaseLineDto(
            l.ProductId,
            products[l.ProductId].Name,
            l.Quantity,
            products[l.ProductId].BaseUnit.Abbreviation,
            l.UnitPrice,
            l.LineTotal)).ToList());
}
