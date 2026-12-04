using FluentAssertions;
using InventarioDespacho.Infrastructure.Services;
using InventarioDespacho.Tests.Common;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Cubre la parte de BackupService que solo depende de AppSettings (no del
/// sistema de archivos ni de copiar inventario.db): configuración de backup
/// automático y la regla de "¿corresponde un backup ahora?" (sección 23,
/// Fase 13). CreateBackupAsync/RestoreBackupAsync/GetBackupsAsync tocan
/// DatabasePathProvider (rutas de %AppData%) y se validan manualmente según el
/// README de la fase, no en este proyecto de pruebas.
/// </summary>
public class BackupServiceSettingsTests : IntegrationTestBase
{
    private readonly BackupService _service;

    public BackupServiceSettingsTests()
    {
        _service = new BackupService(Context);
    }

    [Fact]
    public async Task Sin_configuracion_previa_devuelve_los_valores_por_defecto()
    {
        var settings = await _service.GetSettingsAsync();

        settings.AutoEnabled.Should().BeTrue();
        settings.FrequencyDays.Should().Be(1);
        settings.LastBackupDate.Should().BeNull();
    }

    [Fact]
    public async Task Nunca_se_hizo_backup_entonces_corresponde_uno_ahora()
    {
        var isDue = await _service.IsAutoBackupDueAsync();

        isDue.Should().BeTrue();
    }

    [Fact]
    public async Task Backup_automatico_deshabilitado_nunca_corresponde()
    {
        await _service.UpdateSettingsAsync(autoEnabled: false, frequencyDays: 1);

        var isDue = await _service.IsAutoBackupDueAsync();

        isDue.Should().BeFalse();
    }

    [Fact]
    public async Task Actualizar_configuracion_persiste_los_valores()
    {
        var result = await _service.UpdateSettingsAsync(autoEnabled: false, frequencyDays: 7);

        result.IsSuccess.Should().BeTrue();

        var settings = await _service.GetSettingsAsync();
        settings.AutoEnabled.Should().BeFalse();
        settings.FrequencyDays.Should().Be(7);
    }

    [Fact]
    public async Task Frecuencia_invalida_se_rechaza()
    {
        var result = await _service.UpdateSettingsAsync(autoEnabled: true, frequencyDays: 0);

        result.IsSuccess.Should().BeFalse();
    }
}
