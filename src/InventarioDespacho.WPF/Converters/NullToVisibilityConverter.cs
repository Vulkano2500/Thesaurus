using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Oculta un elemento cuando el valor bindeado es "vacío" en el sentido más
/// amplio: null, una cadena vacía/en blanco, o una colección sin elementos —
/// usado para mostrar mensajes de error/éxito, secciones completas de la UI
/// (ej. un resultado de comparación), o marcadores condicionales (ej. "hay
/// productos por agotarse este día") solo cuando corresponde, sin necesitar una
/// propiedad booleana paralela ("HasError", "HasResult") en cada ViewModel.
/// Cualquier otro valor no nulo (número, DTO, colección con elementos) se
/// muestra.
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return Visibility.Collapsed;
        }

        if (value is string text)
        {
            return string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        if (value is ICollection collection)
        {
            return collection.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        if (value is IEnumerable enumerable)
        {
            return enumerable.GetEnumerator().MoveNext() ? Visibility.Visible : Visibility.Collapsed;
        }

        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
