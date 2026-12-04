using System.Globalization;
using System.Windows.Data;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Envuelve <see cref="Strings.GetUnitName"/> para poder usarlo desde un
/// ItemTemplate de ComboBox (DisplayMemberPath no admite converters — por
/// eso esto no se resuelve con esa propiedad más simple).
/// </summary>
public class UnitNameConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        value is string name ? Strings.Instance.GetUnitName(name) : value ?? string.Empty;

    public object ConvertBack(object? value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
