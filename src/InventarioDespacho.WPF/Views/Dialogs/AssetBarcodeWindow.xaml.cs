using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Infrastructure.Networking;
using InventarioDespacho.WPF.Views.Services;
using Microsoft.Win32;

namespace InventarioDespacho.WPF.Views.Dialogs;

/// <summary>
/// Vista previa e impresión/exportación de etiquetas (Feature 1 del documento
/// de código de barras/fotos/asignación). Recibe una o varias unidades y arma
/// una hoja simple con todas las etiquetas — soporta imprimir varias a la vez,
/// como pedía el documento ("seleccionar varias AssetUnit... generar una hoja
/// con todas"). Código en code-behind, no en un ViewModel: es el mismo patrón
/// que ya usan los demás diálogos de este proyecto (PersonEditWindow,
/// SupplierEditWindow), y acá además tiene sentido especial porque
/// PrintDialog/RenderTargetBitmap son APIs de WPF puras, sin ninguna regla de
/// negocio involucrada — esa regla (que el AssetCode sea válido y único) ya la
/// impuso AssetUnitService antes de llegar hasta acá.
/// </summary>
public partial class AssetBarcodeWindow : Window
{
    private readonly IReadOnlyList<AssetUnitDto> _units;

    public AssetBarcodeWindow(IReadOnlyList<AssetUnitDto> units)
    {
        InitializeComponent();

        _units = units;
        Title = units.Count == 1
            ? $"Etiqueta — {units[0].AssetCode}"
            : $"Etiquetas — {units.Count} unidades";

        RebuildLabels();
    }

    private AssetCodeSymbology SelectedSymbology =>
        QrRadioButton.IsChecked == true ? AssetCodeSymbology.QrCode : AssetCodeSymbology.Code128;

    private void OnSymbologyChanged(object sender, RoutedEventArgs e)
    {
        // El evento Checked de los RadioButton se dispara también durante
        // InitializeComponent, antes de que LabelsPanel exista — sin este
        // chequeo, el primer Checked (el de "Code128" marcado por defecto en el
        // XAML) rompería el constructor con una NullReferenceException.
        if (LabelsPanel is null)
        {
            return;
        }

        RebuildLabels();
    }

    private void RebuildLabels()
    {
        LabelsPanel.Children.Clear();
        var symbology = SelectedSymbology;

        foreach (var unit in _units)
        {
            // Con QR se codifica la URL del portal de Catálogo (para esa unidad
            // exacta) en vez del texto plano del código — así escanearla con el
            // celular abre directo la ficha del activo. Con Code128 no tiene
            // sentido: un lector de código de barras de mano solo entiende el
            // texto plano, no URLs, así que ahí se sigue codificando el
            // AssetCode tal cual (ver la sobrecarga de un solo "code" en
            // BarcodeGenerator, que usa el mismo valor para codificar y mostrar).
            //
            // Se toma la primera URL candidata nada más (no todas, como sí hace
            // el portal de Solicitações al mostrarlas en pantalla): una etiqueta
            // impresa no puede mostrarle a elegir al que la escanea, necesita
            // codificar una sola URL fija. Si la PC tiene varias interfaces de
            // red activas (WiFi + Ethernet), se prioriza igual que
            // GetCandidateUrls ya prioriza (orden de detección de la interfaz).
            var image = new Image
            {
                Source = symbology == AssetCodeSymbology.QrCode
                    ? BarcodeGenerator.Generate(BuildCatalogUrl(unit.AssetCode), unit.AssetCode, symbology)
                    : BarcodeGenerator.Generate(unit.AssetCode, symbology),
                Margin = new Thickness(4),
                Stretch = Stretch.None
            };

            var productLabel = new TextBlock
            {
                Text = unit.ProductName,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 11,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 2, 0, 0)
            };

            var card = new Border
            {
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(8),
                Padding = new Thickness(6),
                Child = new StackPanel { Children = { image, productLabel } }
            };

            LabelsPanel.Children.Add(card);
        }
    }

    /// <summary>
    /// URL del portal de Catálogo para un activo puntual. Si no se detecta
    /// ninguna interfaz de red local activa (PC sin red, o momentáneamente
    /// desconectada), cae de vuelta al AssetCode plano — la etiqueta sigue
    /// siendo útil (identifica el activo a simple vista, e incluso se puede
    /// tipear el código a mano en el portal si la PC recupera la red después),
    /// en vez de fallar la generación de la etiqueta por completo.
    /// </summary>
    private static string BuildCatalogUrl(string assetCode)
    {
        var urls = LanAddressProvider.GetCandidateUrls(App.PortalPort, $"/catalogo/{Uri.EscapeDataString(assetCode)}");
        return urls.Count > 0 ? urls[0] : assetCode;
    }

    private void OnPrintClick(object sender, RoutedEventArgs e)
    {
        var printDialog = new PrintDialog();
        if (printDialog.ShowDialog() != true)
        {
            return;
        }

        // PrintVisual imprime el árbol visual tal cual se ve en pantalla — para
        // la cantidad de etiquetas que se imprimen de una vez en un despacho
        // (decenas, no miles), es más simple y confiable que armar un
        // FixedDocument paginado a mano, con el trade-off de que si algún día
        // se necesitaran cientos de etiquetas en una sola tirada, haría falta
        // paginación real (no implementada acá deliberadamente, por no ser el
        // caso de uso descrito en el documento).
        printDialog.PrintVisual(LabelsPanel, Title);
        StatusTextBlock.Text = "Enviado a la impresora.";
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var saveDialog = new SaveFileDialog
        {
            Filter = "Imagen PNG (*.png)|*.png",
            FileName = _units.Count == 1 ? $"{_units[0].AssetCode}.png" : "etiquetas-activos.png"
        };

        if (saveDialog.ShowDialog() != true)
        {
            return;
        }

        var width = (int)LabelsPanel.ActualWidth;
        var height = (int)LabelsPanel.ActualHeight;

        if (width <= 0 || height <= 0)
        {
            StatusTextBlock.Text = "No hay nada para exportar todavía.";
            return;
        }

        var renderBitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        renderBitmap.Render(LabelsPanel);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

        try
        {
            using var stream = File.Create(saveDialog.FileName);
            encoder.Save(stream);
            StatusTextBlock.Text = "Exportado correctamente.";
        }
        catch (IOException ex)
        {
            System.Windows.MessageBox.Show($"No se pudo guardar el archivo: {ex.Message}", "Error al exportar", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
