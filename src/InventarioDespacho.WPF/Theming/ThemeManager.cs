using System.Windows;

namespace InventarioDespacho.WPF.Theming;

/// <summary>
/// Aplica el tema claro/oscuro fusionando el ResourceDictionary correspondiente
/// (Theme.Light.xaml / Theme.Dark.xaml) en Application.Resources.MergedDictionaries.
/// Los controles que quieran reaccionar al cambio de tema EN CALIENTE (sin
/// reiniciar la app) deben usar DynamicResource para estos brushes, nunca
/// StaticResource — StaticResource resuelve una sola vez, al cargar el XAML, y
/// no se entera de un cambio posterior de diccionario.
/// </summary>
public static class ThemeManager
{
    private static readonly Uri LightThemeUri = new("/Theming/Theme.Light.xaml", UriKind.Relative);
    private static readonly Uri DarkThemeUri = new("/Theming/Theme.Dark.xaml", UriKind.Relative);

    /// <param name="theme">"Dark" para el tema oscuro; cualquier otro valor aplica el claro.</param>
    public static void Apply(string theme)
    {
        var uri = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase) ? DarkThemeUri : LightThemeUri;
        var dictionary = new ResourceDictionary { Source = uri };

        // Explícitamente System.Windows.Application (no solo "Application"): al
        // estar en el namespace InventarioDespacho.WPF.Theming, el compilador
        // encuentra primero el namespace hermano InventarioDespacho.Application
        // (la capa Application de la arquitectura) al resolver "Application" a
        // secas, y nunca llega a mirar el using System.Windows — mismo motivo
        // por el que App.xaml.cs declara "class App : System.Windows.Application"
        // en vez de solo ": Application".
        var mergedDictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;

        // Saca cualquier diccionario de tema aplicado antes (identificado por
        // venir de Theming/Theme.*.xaml) antes de agregar el nuevo — si no,
        // cada cambio de tema iría acumulando diccionarios viejos sin quitar
        // los anteriores.
        for (var i = mergedDictionaries.Count - 1; i >= 0; i--)
        {
            var source = mergedDictionaries[i].Source?.OriginalString;
            if (source is not null && source.Contains("Theming/Theme.", StringComparison.OrdinalIgnoreCase))
            {
                mergedDictionaries.RemoveAt(i);
            }
        }

        mergedDictionaries.Add(dictionary);
    }
}
