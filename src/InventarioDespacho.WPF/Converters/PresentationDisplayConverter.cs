using System.Globalization;
using System.Windows.Data;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Combina el tamaño y la abreviatura de unidad de la presentación de un
/// producto (ProductDto.PresentationSize + PresentationUnitAbbreviation, o los
/// mismos campos de ProductStockDto) en un texto legible — ej. "500 g". Vacío
/// si el producto no tiene presentación definida (ambos campos son opcionales
/// y van de a par — ver ProductFormValidator).
/// </summary>
public class PresentationDisplayConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not decimal size || values[1] is not string unit || string.IsNullOrEmpty(unit))
        {
            return string.Empty;
        }

        return $"{size.ToString("0.##", CultureInfo.CurrentCulture)} {unit}";
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
