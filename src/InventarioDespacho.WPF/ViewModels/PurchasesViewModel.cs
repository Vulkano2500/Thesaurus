using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Pantalla de Compras (sección 11 del documento de arquitectura): un formulario
/// de alta con líneas dinámicas (mismo patrón que Registrar Consumo, Fase 5) y,
/// debajo, el historial de compras recientes.
/// </summary>
public partial class PurchasesViewModel : ViewModelBase
{
    private readonly IPurchaseService _purchaseService;
    private readonly ISupplierService _supplierService;
    private readonly IStockQueryService _stockService;
    private readonly IPersonService _personService;
    private bool _loaded;

    public ObservableCollection<SupplierDto> Suppliers { get; } = new();
    public ObservableCollection<ProductStockDto> AvailableProducts { get; } = new();
    public ObservableCollection<PersonDto> People { get; } = new();
    public ObservableCollection<PurchaseLineItem> Lines { get; } = new();
    public ObservableCollection<PurchaseDto> RecentPurchases { get; } = new();

    [ObservableProperty]
    private SupplierDto? _selectedSupplier;

    [ObservableProperty]
    private PersonDto? _selectedPerson;

    [ObservableProperty]
    private string? _invoiceNumber;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private string? _successMessage;

    public PurchasesViewModel(
        IPurchaseService purchaseService,
        ISupplierService supplierService,
        IStockQueryService stockService,
        IPersonService personService)
    {
        _purchaseService = purchaseService;
        _supplierService = supplierService;
        _stockService = stockService;
        _personService = personService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await ReloadReferenceDataAsync();

        if (Lines.Count == 0)
        {
            Lines.Add(new PurchaseLineItem());
        }

        _loaded = true;
    }

    private async Task ReloadReferenceDataAsync()
    {
        var suppliers = await _supplierService.GetActiveAsync();
        Suppliers.Clear();
        foreach (var supplier in suppliers)
        {
            Suppliers.Add(supplier);
        }

        var people = await _personService.GetActiveAsync();
        People.Clear();
        foreach (var person in people)
        {
            People.Add(person);
        }

        var products = await _stockService.GetOverviewAsync(searchText: null, categoryId: null);
        AvailableProducts.Clear();
        foreach (var product in products)
        {
            AvailableProducts.Add(product);
        }

        var recent = await _purchaseService.GetRecentAsync();
        RecentPurchases.Clear();
        foreach (var purchase in recent)
        {
            RecentPurchases.Add(purchase);
        }
    }

    [RelayCommand]
    private void AddLine() => Lines.Add(new PurchaseLineItem());

    [RelayCommand]
    private void RemoveLine(PurchaseLineItem? line)
    {
        if (line is null)
        {
            return;
        }

        Lines.Remove(line);

        if (Lines.Count == 0)
        {
            Lines.Add(new PurchaseLineItem());
        }
    }

    [RelayCommand]
    private async Task AddSupplierAsync()
    {
        var dialog = new SupplierEditWindow(_supplierService)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true && dialog.SavedSupplier is not null)
        {
            Suppliers.Add(dialog.SavedSupplier);
            SelectedSupplier = dialog.SavedSupplier;
        }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;

        if (SelectedSupplier is null)
        {
            ErrorMessage = Localization.Strings.Instance.PurchasesSelectSupplierError;
            return;
        }

        var formLines = new List<PurchaseLineFormDto>();
        foreach (var line in Lines)
        {
            if (line.SelectedProduct is null && string.IsNullOrWhiteSpace(line.QuantityText) && string.IsNullOrWhiteSpace(line.UnitPriceText))
            {
                continue; // Fila vacía: se ignora.
            }

            if (line.SelectedProduct is null)
            {
                ErrorMessage = Localization.Strings.Instance.PurchasesIncompleteLineError;
                return;
            }

            if (!decimal.TryParse(line.QuantityText, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity))
            {
                ErrorMessage = string.Format(Localization.Strings.Instance.ConsumptionInvalidQuantityErrorTemplate, line.SelectedProduct.Name);
                return;
            }

            if (!decimal.TryParse(line.UnitPriceText, NumberStyles.Number, CultureInfo.CurrentCulture, out var unitPrice))
            {
                ErrorMessage = string.Format(Localization.Strings.Instance.PurchasesInvalidUnitPriceErrorTemplate, line.SelectedProduct.Name);
                return;
            }

            formLines.Add(new PurchaseLineFormDto(line.SelectedProduct.ProductId, quantity, unitPrice));
        }

        if (formLines.Count == 0)
        {
            ErrorMessage = Localization.Strings.Instance.PurchasesAddAtLeastOneLineError;
            return;
        }

        IsBusy = true;
        try
        {
            var form = new PurchaseFormDto(
                SelectedSupplier.Id,
                DateTime.Now,
                string.IsNullOrWhiteSpace(InvoiceNumber) ? null : InvoiceNumber,
                SelectedPerson?.Id,
                string.IsNullOrWhiteSpace(Notes) ? null : Notes,
                formLines);

            var result = await _purchaseService.RegisterAsync(form);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error;
                return;
            }

            SuccessMessage = string.Format(
                Localization.Strings.Instance.PurchasesSuccessMessageTemplate, result.Value.Lines.Count, result.Value.TotalAmount);

            Lines.Clear();
            Lines.Add(new PurchaseLineItem());
            InvoiceNumber = null;
            Notes = null;
            await ReloadReferenceDataAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
