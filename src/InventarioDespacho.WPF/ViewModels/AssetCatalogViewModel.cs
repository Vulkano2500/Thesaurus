using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Infrastructure.Networking;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la pantalla "Catálogo": muestra la(s) URL(s) del portal de
/// consulta de activos (InventarioDespacho.Portal/Pages/CatalogoEndpoints.cs)
/// para que el usuario las comparta o las tenga a mano — mismo servidor
/// Kestrel y mismo puerto que ya usa el portal de Solicitações, un portal
/// nuevo más sobre el mismo proceso.
///
/// A diferencia de SupplyRequestsViewModel, acá no hay nada para cargar,
/// aprobar ni rechazar: el portal de Catálogo es de solo lectura (se navega
/// escaneando el QR de cada activo, no completando un formulario), así que
/// este ViewModel es deliberadamente mucho más chico — solo resuelve y
/// comparte la URL base.
/// </summary>
public partial class AssetCatalogViewModel : ViewModelBase
{
    /// <summary>Ver el comentario de PortalUrls en SupplyRequestsViewModel — mismo criterio acá.</summary>
    public ObservableCollection<string> PortalUrls { get; } = new();

    [ObservableProperty]
    private string? _statusMessage;

    public AssetCatalogViewModel()
    {
        // Mismo puerto que PortalStartup/App.xaml.cs (App.PortalPort) y mismo
        // helper que SupplyRequestsViewModel — la única diferencia es el path
        // base: acá "/catalogo" en vez de "/solicitar" (sin código de activo:
        // esto es la URL raíz para navegar manualmente o pegar en un
        // celular, no la de una etiqueta puntual — esa ya trae su propio
        // código, ver AssetBarcodeWindow.xaml.cs).
        foreach (var url in LanAddressProvider.GetCandidateUrls(App.PortalPort, "/catalogo"))
        {
            PortalUrls.Add(url);
        }

        if (PortalUrls.Count == 0)
        {
            PortalUrls.Add(Strings.Instance.SupplyRequestsNoNetworkMessage);
        }
    }

    /// <summary>
    /// Sin datos que cargar de ningún servicio — existe solo para que
    /// MainViewModel.ShowAssetCatalogAsync tenga el mismo shape que el resto
    /// de los ShowXAsync (todos llaman EnsureLoadedAsync sin condicionar según
    /// la pantalla), sin que eso obligue a cada pantalla a tener trabajo real
    /// que hacer.
    /// </summary>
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
            // Ver el mismo catch en SupplyRequestsViewModel.CopyPortalUrl.
            StatusMessage = Strings.Instance.SupplyRequestsCopyFailedStatus;
        }
    }
}
