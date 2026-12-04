namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// Notifica en memoria, dentro del mismo proceso, que una solicitud de
/// suministro cambió de estado (Paso 6 del documento de implementación del
/// portal). Registrado como Singleton: el evento debe ser el mismo objeto para
/// todo el proceso, sin importar si quien lo dispara (SupplyRequestService,
/// scope de escritorio o de un circuito de Blazor) y quien lo escucha (una
/// página "/estado/{codigo}" abierta en el navegador de otro dispositivo) están
/// en scopes de DI completamente distintos — es justamente lo que hace que la
/// actualización en tiempo real sea "prácticamente gratis" al compartir
/// proceso, sin necesitar polling ni una cola de mensajes externa.
/// </summary>
public interface ISupplyRequestNotifier
{
    /// <summary>Se dispara con el Id de la solicitud que cambió de estado.</summary>
    event Action<int>? RequestStatusChanged;

    void NotifyChanged(int requestId);
}
