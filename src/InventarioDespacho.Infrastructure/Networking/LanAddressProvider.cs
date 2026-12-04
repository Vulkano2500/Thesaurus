using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace InventarioDespacho.Infrastructure.Networking;

/// <summary>
/// Detecta las direcciones IPv4 de red local de esta PC, para que la app de
/// escritorio pueda mostrarle al usuario la URL exacta que debe compartir con
/// el resto del despacho (ver Paso 3 del documento de implementación del
/// portal). <c>127.0.0.1</c>/<c>localhost</c> no sirve para esto: solo la PC
/// que corre la app podría abrir esa dirección.
///
/// Se recorren las interfaces de red en vez de usar
/// <c>Dns.GetHostEntry(Dns.GetHostName())</c> a secas porque ese método puede
/// devolver direcciones de adaptadores desconectados o virtuales (VPN,
/// hipervisores) sin indicar cuál está realmente activa — filtrar por
/// <see cref="OperationalStatus.Up"/> y excluir loopback da una lista más
/// confiable, aunque en PCs con varias interfaces activas (ej. WiFi + Ethernet)
/// puede seguir devolviendo más de una: por eso el documento pide mostrarlas
/// todas y dejar que el usuario identifique la correcta, en vez de adivinar.
/// </summary>
public static class LanAddressProvider
{
    /// <summary>Direcciones IPv4 candidatas de esta PC en la red local (puede haber más de una).</summary>
    public static IReadOnlyList<IPAddress> GetCandidateAddresses()
    {
        var addresses = new List<IPAddress>();

        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (var unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
            {
                if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(unicastAddress.Address))
                {
                    addresses.Add(unicastAddress.Address);
                }
            }
        }

        return addresses;
    }

    /// <summary>
    /// URLs completas listas para mostrar en la UI (ej. "http://192.168.1.5:5080/solicitar"),
    /// una por cada dirección candidata detectada.
    /// </summary>
    public static IReadOnlyList<string> GetCandidateUrls(int port, string path = "/solicitar") =>
        GetCandidateAddresses()
            .Select(address => $"http://{address}:{port}{path}")
            .ToList();
}
