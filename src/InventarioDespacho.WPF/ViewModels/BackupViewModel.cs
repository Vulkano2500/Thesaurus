using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// ViewModel de la pantalla Backups (sección 23, Fase 13): lista de backups
/// existentes, backup manual, restaurar (con doble confirmación) y configuración
/// de backup automático.
/// </summary>
public partial class BackupViewModel : ViewModelBase
{
    private readonly IBackupService _backupService;
    private bool _loaded;

    public ObservableCollection<BackupInfoDto> Backups { get; } = new();

    [ObservableProperty]
    private BackupInfoDto? _selectedBackup;

    [ObservableProperty]
    private bool _autoBackupEnabled;

    [ObservableProperty]
    private int _frequencyDays;

    [ObservableProperty]
    private DateTime? _lastBackupDate;

    [ObservableProperty]
    private string? _statusMessage;

    public BackupViewModel(IBackupService backupService)
    {
        _backupService = backupService;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            return;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var settings = await _backupService.GetSettingsAsync();
            AutoBackupEnabled = settings.AutoEnabled;
            FrequencyDays = settings.FrequencyDays;
            LastBackupDate = settings.LastBackupDate;

            var backups = await _backupService.GetBackupsAsync();
            Backups.Clear();
            foreach (var backup in backups)
            {
                Backups.Add(backup);
            }

            _loaded = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _backupService.CreateBackupAsync();
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.BackupCreateErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = string.Format(Strings.Instance.BackupCreatedMessageTemplate, result.Value.FileName);
            await LoadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (SelectedBackup is null)
        {
            return;
        }

        // Doble confirmación explícita, tal como pide el plan de la Fase 13:
        // restaurar reemplaza todos los datos actuales.
        var firstConfirm = System.Windows.MessageBox.Show(
            string.Format(Strings.Instance.BackupRestoreConfirmTemplate, SelectedBackup.FileName, SelectedBackup.CreatedAt.ToString("g")),
            Strings.Instance.BackupRestoreTitle,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (firstConfirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        var secondConfirm = System.Windows.MessageBox.Show(
            Strings.Instance.BackupRestoreSecondConfirm,
            Strings.Instance.BackupRestoreConfirmTitle,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (secondConfirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _backupService.RestoreBackupAsync(SelectedBackup.FileName);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.BackupRestorePrepareErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            System.Windows.MessageBox.Show(
                Strings.Instance.BackupRestoreReadyMessage,
                Strings.Instance.BackupRestartRequiredTitle,
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);

            StatusMessage = Strings.Instance.BackupRestorePendingStatus;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _backupService.UpdateSettingsAsync(AutoBackupEnabled, FrequencyDays);
            if (!result.IsSuccess)
            {
                System.Windows.MessageBox.Show(result.Error, Strings.Instance.BackupSettingsErrorTitle, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            StatusMessage = Strings.Instance.BackupSettingsSavedStatus;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
