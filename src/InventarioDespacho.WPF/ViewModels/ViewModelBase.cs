using CommunityToolkit.Mvvm.ComponentModel;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Base común para todos los ViewModels de la aplicación. Por ahora solo envuelve
/// ObservableObject de CommunityToolkit.Mvvm; se amplía si en fases posteriores
/// aparece comportamiento repetido entre ViewModels (ej. manejo de "cargando...").
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;
}
