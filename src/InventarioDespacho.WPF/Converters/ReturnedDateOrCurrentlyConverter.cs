using System.Globalization;
using System.Windows.Data;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Converters;

/// <summary>
/// Formatea la fecha de devolución de una asignación de activo (AssetUnitsView,
/// historial de asignación), o el texto "actualmente"/"atualmente" si todavía
/// no se devolvió (ReturnedAt es null). No se puede resolver esto con
/// TargetNullValue en el binding porque ese texto tiene que traducirse según
/// el idioma activo — TargetNullValue es un literal fijo del XAML, no admite
/// un binding dinámico a Strings.Instance.
/// </summary>
public class ReturnedDateOrCurrentlyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
        value is DateTime returnedAt ? returnedAt.ToString("d") : Strings.Instance.AssetUnitsCurrentlyLabel;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
