using System.Globalization;
using System.Windows.Data;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Traduce, solo para mostrar, los 4 valores fijos que
/// <c>ComparisonService.CalculateVariation</c> (capa de Aplicación) devuelve
/// siempre en español: "Aumento", "Disminución", "Sin variación", "Sin
/// historial suficiente para calcular variación". Esa capa no depende de
/// <see cref="Strings"/> (ni debería — es lógica de negocio, no de UI), así
/// que la traducción se resuelve acá, en el converter que ya se usa para
/// pintar el color del texto (ver TrendStyle en ComparisonView.xaml).
///
/// Si el texto no matchea ninguno de los 4 (no debería pasar salvo que
/// ComparisonService cambie), se devuelve tal cual — mejor mostrar el
/// español "de más" que romper el binding.
/// </summary>
public class ComparisonTrendConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string trend)
        {
            return value ?? string.Empty;
        }

        return trend switch
        {
            "Aumento" => Strings.Instance.ComparisonTrendIncrease,
            "Disminución" => Strings.Instance.ComparisonTrendDecrease,
            "Sin variación" => Strings.Instance.ComparisonTrendNoVariation,
            "Sin historial suficiente para calcular variación" => Strings.Instance.ComparisonTrendInsufficientHistory,
            _ => trend
        };
    }

    public object ConvertBack(object? value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
