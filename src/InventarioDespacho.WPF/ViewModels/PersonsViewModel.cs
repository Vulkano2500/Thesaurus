using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Views.Dialogs;

namespace InventarioDespacho.WPF.ViewModels;

public partial class PersonsViewModel : ViewModelBase
{
    private readonly IPersonService _personService;
    private readonly IAssetUnitService _assetUnitService;
    private bool _loaded;

    public ObservableCollection<PersonDto> People { get; } = new();

    /// <summary>
    /// Equipos actualmente asignados a la persona seleccionada (Feature 3 del
    /// documento de código de barras/fotos/asignación) — laptop, teclado,
    /// mouse, monitor, etc., cada uno un AssetUnit de un Product distinto.
    /// </summary>
    public ObservableCollection<AssetUnitDto> AssignedAssets { get; } = new();

    [ObservableProperty]
    private PersonDto? _selectedPerson;

    public PersonsViewModel(IPersonService personService, IAssetUnitService assetUnitService)
    {
        _personService = personService;
        _assetUnitService = assetUnitService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var people = await _personService.GetAllAsync();

            People.Clear();
            foreach (var person in people)
            {
                People.Add(person);
            }

            _loaded = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        var dialog = new PersonEditWindow(_personService)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        if (SelectedPerson is null)
        {
            return;
        }

        var dialog = new PersonEditWindow(_personService, SelectedPerson)
        {
            Owner = App.Current.MainWindow
        };

        if (dialog.ShowDialog() == true)
        {
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedPerson is null)
        {
            return;
        }

        var result = SelectedPerson.IsActive
            ? await _personService.DeactivateAsync(SelectedPerson.Id)
            : await _personService.ReactivateAsync(SelectedPerson.Id);

        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error;
            System.Windows.MessageBox.Show(result.Error, "No se pudo completar la operación", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        await LoadAsync();
    }

    partial void OnSelectedPersonChanged(PersonDto? value)
    {
        _ = LoadAssignedAssetsAsync();
    }

    private async Task LoadAssignedAssetsAsync()
    {
        AssignedAssets.Clear();

        if (SelectedPerson is null)
        {
            return;
        }

        var assets = await _assetUnitService.GetAssignedToPersonAsync(SelectedPerson.Id);
        foreach (var asset in assets)
        {
            AssignedAssets.Add(asset);
        }
    }
}
