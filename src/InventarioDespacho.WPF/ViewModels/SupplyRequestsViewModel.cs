using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Infrastructure.Networking;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la pantalla "Solicitudes" (portal web de red local, ver
/// documento de implementación del portal, Paso 8): lista de solicitudes
/// pendientes/historial, aprobar/rechazar, y la(s) URL(s) del portal para que
/// el usuario las comparta con el resto del despacho.
/// </summary>
public partial class SupplyRequestsViewModel : ViewModelBase
{
    private readonly ISupplyRequestService _requestService;
    private readonly ISupplyRequestNotifier _notifier;
    private bool _loaded;

    public ObservableCollection<SupplyRequestDto> PendingRequests { get; } = new();
    public ObservableCollection<SupplyRequestDto> RecentHistory { get; } = new();

    /// <summary>
    /// URLs candidatas para compartir (puede haber más de una si la PC tiene
    /// varias interfaces de red activas — ver comentario en LanAddressProvider).
    /// Se calculan una sola vez: la IP de LAN de una PC de oficina no cambia
    /// mientras la app sigue abierta.
    /// </summary>
    public ObservableCollection<string> PortalUrls { get; } = new();

    [ObservableProperty]
    private SupplyRequestDto? _selectedPendingRequest;

    [ObservableProperty]
    private string? _reviewNotes;

    [ObservableProperty]
    private string? _statusMessage;

    public SupplyRequestsViewModel(ISupplyRequestService requestService, ISupplyRequestNotifier notifier)
    {
        _requestService = requestService;
        _notifier = notifier;

        // El notifier es Singleton para todo el proceso (ver ISupplyRequestNotifier):
        // se dispara tanto al crear una solicitud desde el portal como al
        // aprobar/rechazar desde acá mismo. Nos suscribimos una sola vez, para
        // toda la vida de la app — este ViewModel y el notifier viven ambos
        // hasta que se cierra el proceso, así que no hace falta desuscribirse.
        // El evento puede llegar desde el hilo del servidor Kestrel del portal
        // (alguien completando /solicitar desde el celular), no del hilo de UI
        // de WPF, así que hay que despachar el refresco al Dispatcher.
        _notifier.RequestStatusChanged += _ =>
        {
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(async () => await LoadAsync());
        };

        // Mismo puerto que usa PortalStartup/App.xaml.cs para levantar Kestrel
        // (App.PortalPort) — se referencia directamente en vez de repetir el
        // número acá, para que no puedan quedar desincronizados.
        foreach (var url in LanAddressProvider.GetCandidateUrls(App.PortalPort))
        {
            PortalUrls.Add(url);
        }

        if (PortalUrls.Count == 0)
        {
            PortalUrls.Add(Strings.Instance.SupplyRequestsNoNetworkMessage);
        }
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
            var pending = await _requestService.GetPendingAsync();
            PendingRequests.Clear();
            foreach (var request in pending)
            {
                PendingRequests.Add(request);
            }

            var recent = await _requestService.GetRecentAsync();
            RecentHistory.Clear();
            foreach (var request in recent)
            {
                RecentHistory.Add(request);
            }

            _loaded = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ApproveAsync()
    {
        if (SelectedPendingRequest is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _requestService.ApproveAsync(SelectedPendingRequest.Id, ReviewNotes);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.SupplyRequestsApproveErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.SupplyRequestsApprovedStatus;
            ReviewNotes = null;
            await LoadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RejectAsync()
    {
        if (SelectedPendingRequest is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _requestService.RejectAsync(SelectedPendingRequest.Id, ReviewNotes);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.SupplyRequestsRejectErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.SupplyRequestsRejectedStatus;
            ReviewNotes = null;
            await LoadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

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
            // El portapapeles de Windows puede fallar transitoriamente si otro
            // proceso lo tiene bloqueado justo en ese instante; no es un error
            // que amerite un log ni romper la pantalla, solo reintentar copiar.
            StatusMessage = Strings.Instance.SupplyRequestsCopyFailedStatus;
        }
    }
}
