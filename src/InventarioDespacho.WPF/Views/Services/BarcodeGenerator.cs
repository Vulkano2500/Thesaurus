using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.Rendering;

namespace InventarioDespacho.WPF.Views.Services;

/// <summary>
/// Qué tipo de código imprimir para una etiqueta de <c>AssetUnit</c>. Vive acá,
/// no en Domain: es una elección de presentación/impresión sobre CÓMO mostrar
/// el <c>AssetCode</c>, no una propiedad del activo en sí — el mismo
/// AssetCode "AST-000123" puede imprimirse como barras o como QR
/// indistintamente, según qué lector tenga el despacho a mano.
/// </summary>
public enum AssetCodeSymbology
{
    Code128,
    QrCode
}

/// <summary>
/// Genera la imagen de una etiqueta (código + texto legible debajo) a partir
/// del <c>AssetCode</c> de una unidad (Feature 1 del documento de código de
/// barras/fotos/asignación). Vive en la capa WPF, no en Application: es
/// puramente un detalle de presentación/impresión — la validación de que el
/// código sea válido y único (la parte que SÍ es una regla de negocio) la hace
/// <c>AssetUnitService</c>, no esta clase.
///
/// Usa ZXing.Net porque es una librería local que no depende de ningún
/// servicio externo (requisito no funcional del documento: debe funcionar sin
/// conexión), y porque el mismo <see cref="BarcodeWriter{TOutput}"/> cubre
/// tanto Code128 como QR con solo cambiar <see cref="BarcodeFormat"/> — no
/// hace falta una librería distinta para cada símbolo.
/// </summary>
public static class BarcodeGenerator
{
    private const int LabelPadding = 10;
    private const int TextAreaHeight = 30;

    /// <summary>
    /// Genera la etiqueta completa: el código (barras o QR) con
    /// <paramref name="displayText"/> legible debajo, lista para imprimir o
    /// exportar a PNG.
    /// </summary>
    /// <param name="encodedContent">
    /// Lo que efectivamente queda codificado dentro del símbolo. Para Code128
    /// esto siempre es el AssetCode tal cual (un lector de código de barras no
    /// entiende URLs). Para QR puede ser la URL completa del portal de
    /// Catálogo (ver AssetBarcodeWindow.xaml.cs) — así escanear la etiqueta
    /// abre directo la ficha del activo en el celular, en vez de solo mostrar
    /// el texto plano del código.
    /// </param>
    /// <param name="displayText">
    /// El texto legible impreso debajo del símbolo — siempre el AssetCode
    /// corto (ej. "AST-000123"), nunca la URL completa: alguien mirando la
    /// etiqueta a simple vista quiere identificar el activo, no una URL larga.
    /// </param>
    public static BitmapSource Generate(string encodedContent, string displayText, AssetCodeSymbology symbology)
    {
        var symbolBitmap = symbology == AssetCodeSymbology.QrCode
            ? GenerateQrCode(encodedContent)
            : GenerateCode128(encodedContent);

        return ComposeWithLabel(symbolBitmap, displayText);
    }

    /// <summary>Sobrecarga para cuando lo codificado y lo mostrado son el mismo texto (el caso normal, sin URL de portal).</summary>
    public static BitmapSource Generate(string code, AssetCodeSymbology symbology) => Generate(code, code, symbology);

    private static WriteableBitmap GenerateCode128(string code)
    {
        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions
            {
                Width = 320,
                Height = 110,
                Margin = 6,
                // PureBarcode = true: le pedimos a ZXing que NO dibuje su propio
                // texto — lo componemos nosotros en ComposeWithLabel con una
                // tipografía y tamaño consistentes entre Code128 y QR, en vez de
                // depender del renderer por defecto de cada símbolo.
                PureBarcode = true
            }
        };

        return ToWriteableBitmap(writer.Write(code));
    }

    private static WriteableBitmap GenerateQrCode(string code)
    {
        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new QrCodeEncodingOptions
            {
                Width = 220,
                Height = 220,
                Margin = 2,
                ErrorCorrection = ZXing.QrCode.Internal.ErrorCorrectionLevel.M
            }
        };

        return ToWriteableBitmap(writer.Write(code));
    }

    /// <summary>
    /// Convierte el <see cref="PixelData"/> (BGRA32 crudo) que entrega
    /// <see cref="BarcodeWriterPixelData"/> —la clase del paquete base ZXing.Net,
    /// sin depender de ningún binding de plataforma— en un <see cref="WriteableBitmap"/> de WPF.
    /// </summary>
    private static WriteableBitmap ToWriteableBitmap(PixelData pixelData)
    {
        var bitmap = new WriteableBitmap(pixelData.Width, pixelData.Height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(
            new Int32Rect(0, 0, pixelData.Width, pixelData.Height),
            pixelData.Pixels,
            pixelData.Width * 4,
            0);
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource ComposeWithLabel(WriteableBitmap symbolBitmap, string label)
    {
        var totalWidth = symbolBitmap.PixelWidth + LabelPadding * 2;
        var totalHeight = symbolBitmap.PixelHeight + TextAreaHeight + LabelPadding * 2;

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, totalWidth, totalHeight));
            context.DrawImage(symbolBitmap, new Rect(LabelPadding, LabelPadding, symbolBitmap.PixelWidth, symbolBitmap.PixelHeight));

            var formattedText = new FormattedText(
                label,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface("Consolas"),
                16,
                Brushes.Black,
                1.0); // pixelsPerDip fijo: la etiqueta se renderiza a un bitmap offscreen para imprimir/exportar, no directamente sobre el árbol visual de una ventana, así que no depende del DPI de ninguna pantalla en particular.

            var textX = (totalWidth - formattedText.Width) / 2;
            var textY = LabelPadding + symbolBitmap.PixelHeight + (TextAreaHeight - formattedText.Height) / 2;
            context.DrawText(formattedText, new Point(textX, textY));
        }

        var renderBitmap = new RenderTargetBitmap(totalWidth, totalHeight, 96, 96, PixelFormats.Pbgra32);
        renderBitmap.Render(visual);
        renderBitmap.Freeze(); // Freeze: se va a usar desde el hilo de UI para mostrar e imprimir, pero conviene poder pasarla entre métodos sin atarla al hilo que la creó.
        return renderBitmap;
    }
}