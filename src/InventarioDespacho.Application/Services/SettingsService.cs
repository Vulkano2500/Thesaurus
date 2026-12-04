using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class SettingsService : ISettingsService
{
    private const string LanguageKey = "UI.Language";
    private const string ThemeKey = "UI.Theme";

    private const string DefaultLanguage = "es";
    private const string DefaultTheme = "Light";

    private static readonly HashSet<string> ValidLanguages = new(StringComparer.OrdinalIgnoreCase) { "es", "pt-BR" };
    private static readonly HashSet<string> ValidThemes = new(StringComparer.OrdinalIgnoreCase) { "Light", "Dark" };

    private readonly IAppSettingRepository _settings;
    private readonly IUnitOfWork _unitOfWork;

    public SettingsService(IAppSettingRepository settings, IUnitOfWork unitOfWork)
    {
        _settings = settings;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserPreferencesDto> GetPreferencesAsync(CancellationToken cancellationToken = default)
    {
        var language = await _settings.GetValueAsync(LanguageKey, cancellationToken);
        var theme = await _settings.GetValueAsync(ThemeKey, cancellationToken);

        return new UserPreferencesDto(
            language is not null && ValidLanguages.Contains(language) ? language : DefaultLanguage,
            theme is not null && ValidThemes.Contains(theme) ? theme : DefaultTheme);
    }

    public async Task<Result> SavePreferencesAsync(UserPreferencesDto preferences, CancellationToken cancellationToken = default)
    {
        if (!ValidLanguages.Contains(preferences.Language))
        {
            return Result.Failure($"Idioma no reconocido: \"{preferences.Language}\".");
        }

        if (!ValidThemes.Contains(preferences.Theme))
        {
            return Result.Failure($"Tema no reconocido: \"{preferences.Theme}\".");
        }

        await _settings.SetValueAsync(LanguageKey, preferences.Language, cancellationToken);
        await _settings.SetValueAsync(ThemeKey, preferences.Theme, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
