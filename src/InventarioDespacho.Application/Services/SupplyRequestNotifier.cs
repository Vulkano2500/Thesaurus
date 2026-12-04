using InventarioDespacho.Application.Interfaces;

namespace InventarioDespacho.Application.Services;

/// <summary>Ver <see cref="ISupplyRequestNotifier"/> para el porqué de esta clase y de su ciclo de vida Singleton.</summary>
public class SupplyRequestNotifier : ISupplyRequestNotifier
{
    public event Action<int>? RequestStatusChanged;

    public void NotifyChanged(int requestId) => RequestStatusChanged?.Invoke(requestId);
}
