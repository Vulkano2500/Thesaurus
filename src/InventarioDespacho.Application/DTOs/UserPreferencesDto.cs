namespace InventarioDespacho.Application.DTOs;

/// <summary>
/// Preferencias de interfaz de la app de escritorio — pantalla de
/// Configuración. Se persisten en AppSetting bajo las claves "UI.Language" y
/// "UI.Theme" (ver ISettingsService), no en una tabla propia: son solo dos
/// valores, y AppSetting ya existe justo para esto.
/// </summary>
/// <param name="Language">"es" o "pt-BR".</param>
/// <param name="Theme">"Light" o "Dark".</param>
public record UserPreferencesDto(string Language, string Theme);
