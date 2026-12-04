using System.Windows;
using InventarioDespacho.WPF.ViewModels;

namespace InventarioDespacho.WPF;

/// <summary>
/// Ventana principal: aloja el sidebar de navegación y el área de contenido.
/// Su DataContext es MainViewModel, resuelto a través del contenedor de DI.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Carga la pantalla de arranque (Dashboard) apenas la ventana está lista.
        // No se hace en el constructor de MainViewModel para no bloquear la
        // resolución del contenedor de DI con una llamada async.
        Loaded += async (_, _) => await viewModel.ShowDashboardCommand.ExecuteAsync(null);
    }
}
