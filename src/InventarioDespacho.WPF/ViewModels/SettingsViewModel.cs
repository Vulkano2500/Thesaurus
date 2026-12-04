using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;
using InventarioDespacho.WPF.Theming;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Pantalla de Configuración: idioma de la interfaz y tema claro/oscuro.
/// Alcance de esta fase: el idioma solo traduce el menú de navegación y esta
/// misma pantalla (ver Strings) — el resto de las pantallas se migra
/// incrementalmente más adelante. El tema sí se aplica de inmediato a toda la
/// ventana principal y esta pantalla (ThemeManager usa DynamicResource).
///
/// Rediseño (Fase 3 del rediseño de interfaz): un único botón "Guardar
/// cambios" para todas las opciones, habilitado solo cuando algo cambió
/// desde la última carga/guardado (<see cref="HasPendingChanges"/>). Esto es
/// puramente de UI — la persistencia sigue siendo la misma llamada a
/// <see cref="ISettingsService"/> de siempre.
/// </summary>
public partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;

    // Snapshot del último valor guardado (o cargado), para poder detectar si
    // el usuario tiene cambios sin guardar comparando contra el valor actual.
    private int _savedLanguageIndex;
    private bool _savedIsDarkTheme;

    /// <summary>
    /// Nombres de cada idioma en SU PROPIO idioma (no traducidos según el
    /// idioma actual): un selector de idioma tiene que poder encontrarse a sí
    /// mismo sin importar en qué idioma esté la UI en este momento — por eso
    /// esto no sale de <see cref="Strings"/>.
    /// </summary>
    public IReadOnlyList<string> LanguageOptions { get; } = new[] { "Español", "Português (Brasil)" };

    [ObservableProperty]
    private int _selectedLanguageIndex;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _hasPendingChanges;

    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    partial void OnSelectedLanguageIndexChanged(int value) => RecomputePendingChanges();

    partial void OnIsDarkThemeChanged(bool value) => RecomputePendingChanges();

    private void RecomputePendingChanges()
    {
        HasPendingChanges = SelectedLanguageIndex != _savedLanguageIndex || IsDarkTheme != _savedIsDarkTheme;
        SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// A diferencia de otras pantallas (que cachean con un flag "_loaded" para
    /// no repetir consultas), acá siempre se vuelve a leer: son solo dos
    /// valores, la consulta es prácticamente gratis, y así si algo cambió las
    /// preferencias por otro medio se ve reflejado cada vez que se reabre
    /// Configuración.
    /// </summary>
    public async Task EnsureLoadedAsync()
    {
        var preferences = await _settingsService.GetPreferencesAsync();
        SelectedLanguageIndex = string.Equals(preferences.Language, "pt-BR", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        IsDarkTheme = string.Equals(preferences.Theme, "Dark", StringComparison.OrdinalIgnoreCase);

        // Lo que acabamos de cargar pasa a ser el punto de referencia "sin
        // cambios pendientes" — los Setters de arriba ya dispararon
        // RecomputePendingChanges con el snapshot viejo (en 0/false), así que
        // se vuelve a recalcular una vez fijado el snapshot correcto.
        _savedLanguageIndex = SelectedLanguageIndex;
        _savedIsDarkTheme = IsDarkTheme;
        RecomputePendingChanges();
    }

    private bool CanSave() => HasPendingChanges;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var language = SelectedLanguageIndex == 1 ? "pt-BR" : "es";
        var theme = IsDarkTheme ? "Dark" : "Light";

        var result = await _settingsService.SavePreferencesAsync(new UserPreferencesDto(language, theme));
        if (!result.IsSuccess)
        {
            System.Windows.MessageBox.Show(
                result.Error, "No se pudo guardar", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        // El tema se aplica al instante en toda la ventana principal y esta
        // misma pantalla (DynamicResource). El idioma refresca el menú y esta
        // pantalla ahora mismo también, pero el resto de la UI (todavía en
        // español fijo, ver el comentario de la clase) recién queda coherente
        // al reiniciar.
        ThemeManager.Apply(theme);
        Strings.Instance.SetLanguage(language);

        _savedLanguageIndex = SelectedLanguageIndex;
        _savedIsDarkTheme = IsDarkTheme;
        RecomputePendingChanges();
    }
}
