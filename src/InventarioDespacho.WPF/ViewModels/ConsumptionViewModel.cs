using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Pantalla dedicada de registro de consumo (sección 9 del documento de
/// arquitectura). Distinta del diálogo "Nuevo movimiento" de la Fase 4: aquí se
/// arma una lista de productos para UNA persona y se confirma todo junto.
/// </summary>
public partial class ConsumptionViewModel : ViewModelBase
{
    private readonly IConsumptionService _consumptionService;
    private readonly IPersonService _personService;
    private readonly IStockQueryService _stockService;
    private bool _loaded;

    public ObservableCollection<PersonDto> People { get; } = new();
    public ObservableCollection<ProductStockDto> AvailableProducts { get; } = new();
    public ObservableCollection<ConsumptionLineItem> Lines { get; } = new();

    [ObservableProperty]
    private PersonDto? _selectedPerson;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private string? _successMessage;

    public ConsumptionViewModel(
        IConsumptionService consumptionService,
        IPersonService personService,
        IStockQueryService stockService)
    {
        _consumptionService = consumptionService;
        _personService = personService;
        _stockService = stockService;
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
            Lines.Add(new ConsumptionLineItem());
        }

        _loaded = true;
    }

    private async Task ReloadReferenceDataAsync()
    {
        var people = await _personService.GetActiveAsync();
        People.Clear();
        foreach (var person in people)
        {
            People.Add(person);
        }

        // Solo productos Consumibles: a los Reutilizables no se les registra
        // consumo, solo cambios de estado (sección 7 del documento de arquitectura).
        var products = await _stockService.GetOverviewAsync(searchText: null, categoryId: null);
        AvailableProducts.Clear();
        foreach (var product in products.Where(p => p.ProductType == ProductType.Consumible))
        {
            AvailableProducts.Add(product);
        }
    }

    [RelayCommand]
    private void AddLine() => Lines.Add(new ConsumptionLineItem());

    [RelayCommand]
    private async Task AddPersonAsync()
    {
        var dialog = new PersonEditWindow(_personService)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true && dialog.CreatedPerson is not null)
        {
            People.Add(dialog.CreatedPerson);
            SelectedPerson = dialog.CreatedPerson;
        }
    }

    [RelayCommand]
    private void RemoveLine(ConsumptionLineItem? line)
    {
        if (line is null)
        {
            return;
        }

        Lines.Remove(line);

        // Siempre debe quedar al menos una fila para poder seguir agregando.
        if (Lines.Count == 0)
        {
            Lines.Add(new ConsumptionLineItem());
        }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;

        if (SelectedPerson is null)
        {
            ErrorMessage = Localization.Strings.Instance.ConsumptionSelectPersonError;
            return;
        }

        var formLines = new List<ConsumptionLineFormDto>();
        foreach (var line in Lines)
        {
            if (line.SelectedProduct is null && string.IsNullOrWhiteSpace(line.QuantityText))
            {
                continue; // Fila vacía: se ignora en vez de forzar a borrarla.
            }

            if (line.SelectedProduct is null)
            {
                ErrorMessage = Localization.Strings.Instance.ConsumptionLineWithoutProductError;
                return;
            }

            if (!decimal.TryParse(line.QuantityText, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity))
            {
                ErrorMessage = string.Format(Localization.Strings.Instance.ConsumptionInvalidQuantityErrorTemplate, line.SelectedProduct.Name);
                return;
            }

            formLines.Add(new ConsumptionLineFormDto(line.SelectedProduct.ProductId, quantity));
        }

        if (formLines.Count == 0)
        {
            ErrorMessage = Localization.Strings.Instance.ConsumptionAddAtLeastOneLineError;
            return;
        }

        IsBusy = true;
        try
        {
            var form = new ConsumptionFormDto(
                SelectedPerson.Id,
                DateTime.Now,
                string.IsNullOrWhiteSpace(Notes) ? null : Notes,
                formLines);

            var result = await _consumptionService.RegisterAsync(form);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error;
                return;
            }

            SuccessMessage = string.Format(
                Localization.Strings.Instance.ConsumptionSuccessMessageTemplate, result.Value.PersonName, result.Value.LineCount);

            // Limpia el formulario y recarga el stock disponible (ya descontado).
            Lines.Clear();
            Lines.Add(new ConsumptionLineItem());
            Notes = null;
            await ReloadReferenceDataAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
