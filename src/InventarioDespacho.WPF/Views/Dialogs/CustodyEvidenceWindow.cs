using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using InventarioDespacho.Application.DTOs;
using Microsoft.Win32;

namespace InventarioDespacho.WPF.Views.Dialogs;

public sealed class CustodyEvidenceWindow : Window
{
    private readonly TextBox _condition = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly ListBox _photos = new() { MinHeight = 110 };
    private readonly Image _preview = new() { Height = 140, Stretch = System.Windows.Media.Stretch.Uniform };
    private readonly List<string> _paths = new();
    public CustodyEvidenceDto? Evidence { get; private set; }

    public CustodyEvidenceWindow(string title, string assetCode, string custodian)
    {
        Title = title;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.CanResize;
        var panel = new StackPanel { Margin = new Thickness(20) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        panel.Children.Add(new TextBlock { Text = $"{assetCode} — {custodian}", FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = "Descrição do estado físico (obrigatória)", Margin = new Thickness(0, 14, 0, 4) });
        panel.Children.Add(_condition);
        panel.Children.Add(new TextBlock { Text = "Evidências fotográficas (uma ou mais)", Margin = new Thickness(0, 14, 0, 4) });
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(tools);
        var add = new Button { Content = "Adicionar fotos", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
        add.Click += (_, _) => AddPhotos();
        tools.Children.Add(add);
        var remove = new Button { Content = "Remover da seleção", Padding = new Thickness(8, 4, 8, 4) };
        remove.Click += (_, _) =>
        {
            var index = _photos.SelectedIndex;
            if (index < 0) return;
            _paths.RemoveAt(index);
            _photos.Items.RemoveAt(index);
            _preview.Source = null;
        };
        tools.Children.Add(remove);
        panel.Children.Add(_photos);
        _photos.SelectionChanged += (_, _) =>
        {
            _preview.Source = null;
            var index = _photos.SelectedIndex;
            if (index >= 0 && index < _paths.Count)
            {
                try { _preview.Source = LoadPreview(_paths[index]); }
                catch (Exception) { MessageBox.Show(this, "Não foi possível carregar a fotografia.", Title, MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
        };
        panel.Children.Add(_preview);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        panel.Children.Add(actions);
        var cancel = new Button { Content = "Cancelar", IsCancel = true, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0) };
        actions.Children.Add(cancel);
        var confirm = new Button { Content = "Confirmar evidências", IsDefault = true, Padding = new Thickness(12, 6, 12, 6) };
        confirm.Click += (_, _) => Confirm();
        actions.Children.Add(confirm);
    }

    private static BitmapImage LoadPreview(string path)
    {
        using var stream = File.OpenRead(path);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.DecodePixelWidth = 320;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void AddPhotos()
    {
        var picker = new OpenFileDialog { Multiselect = true, CheckFileExists = true,
            Filter = "Imagens (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp", Title = "Selecionar fotografias" };
        if (picker.ShowDialog(this) != true) return;
        foreach (var path in picker.FileNames)
        {
            if (_paths.Contains(path, StringComparer.OrdinalIgnoreCase)) continue;
            try { _ = LoadPreview(path); }
            catch (Exception)
            {
                MessageBox.Show(this, $"Arquivo de imagem inválido ou inacessível: {Path.GetFileName(path)}", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                continue;
            }
            _paths.Add(path);
            _photos.Items.Add(Path.GetFileName(path));
        }
        if (_photos.Items.Count > 0) _photos.SelectedIndex = _photos.Items.Count - 1;
    }

    private void Confirm()
    {
        if (string.IsNullOrWhiteSpace(_condition.Text) || _paths.Count == 0)
        {
            MessageBox.Show(this, "Descreva o estado físico e adicione pelo menos uma fotografia.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        foreach (var path in _paths)
        {
            try { _ = LoadPreview(path); }
            catch (Exception)
            {
                MessageBox.Show(this, $"Fotografia inválida ou indisponível: {Path.GetFileName(path)}", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        Evidence = new CustodyEvidenceDto(_condition.Text.Trim(), _paths.ToArray());
        DialogResult = true;
    }
}
