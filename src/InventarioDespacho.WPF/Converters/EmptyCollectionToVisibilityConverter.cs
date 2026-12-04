using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Inverso de <see cref="NullToVisibilityConverter"/>: muestra el elemento
/// SOLO cuando el valor es "vacío" (null, colección sin elementos, cadena en
/// blanco). Pensado para mensajes de placeholder tipo "sin equipos asignados
/// actualmente" que deben desaparecer apenas hay al menos un elemento real que
/// mostrar, sin necesitar una propiedad booleana paralela en el ViewModel.
/// </summary>
public class EmptyCollectionToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return Visibility.Visible;
        }

        if (value is int count)
        {
            // Soporta bindear directamente a la propiedad "Count" de una
            // colección (ej. "AssignedAssets.Count"): a diferencia de bindear la
            // colección entera, "Count" SÍ dispara PropertyChanged en cada
            // Add/Remove/Clear (ObservableCollection lo expone así), por lo que
            // es la forma correcta de reaccionar a cambios de contenido acá.
            return count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (value is string text)
        {
            return string.IsNullOrWhiteSpace(text) ? Visibility.Visible : Visibility.Collapsed;
        }

        if (value is ICollection collection)
        {
            return collection.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        if (value is IEnumerable enumerable)
        {
            return enumerable.GetEnumerator().MoveNext() ? Visibility.Collapsed : Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
