using System.Globalization;
using System.Windows.Data;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Invierte un bool en ambas direcciones — usado en Configurações para que
/// los dos RadioButton "Claro"/"Oscuro" se pinten a partir de la misma
/// propiedad <c>IsDarkTheme</c> sin necesitar una segunda propiedad
/// "IsLightTheme" en el ViewModel: "Oscuro" bindea IsDarkTheme directo,
/// "Claro" bindea IsDarkTheme a través de este converter.
/// </summary>
public class InverseBooleanConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && !b;

    public object ConvertBack(object? value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && !b;
}
