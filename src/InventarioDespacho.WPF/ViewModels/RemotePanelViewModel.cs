using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Infrastructure.Networking;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la pantalla "Painel remoto" — comparte la URL del panel de
/// solo lectura (InventarioDespacho.Portal/Pages/PanelEndpoints.cs) para que
/// alguien pueda consultar el estado del negocio desde otro dispositivo sin
/// poder modificar nada. Mismo patrón exacto que AssetCatalogViewModel (ver
/// su comentario) — sin nada que cargar/aprobar, solo resuelve y comparte
/// la URL.
/// </summary>
public partial class RemotePanelViewModel : ViewModelBase
{
    public ObservableCollection<string> PortalUrls { get; } = new();

    [ObservableProperty]
    private string? _statusMessage;

    public RemotePanelViewModel()
    {
        foreach (var url in LanAddressProvider.GetCandidateUrls(App.PortalPort, "/panel"))
        {
            PortalUrls.Add(url);
        }

        if (PortalUrls.Count == 0)
        {
            PortalUrls.Add(Strings.Instance.SupplyRequestsNoNetworkMessage);
        }
    }

    public Task EnsureLoadedAsync() => Task.CompletedTask;

    [RelayCommand]
    private void CopyPortalUrl(string? url)
    {
        var toCopy = url ?? PortalUrls.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(toCopy))
        {
            return;
        }

        try
        {
            System.Windows.Clipboard.SetText(toCopy);
            StatusMessage = Strings.Instance.SupplyRequestsCopiedStatus;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            StatusMessage = Strings.Instance.SupplyRequestsCopyFailedStatus;
        }
    }
}
