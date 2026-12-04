using System.Windows.Controls;

namespace InventarioDespacho.WPF.Views;

public partial class ReportsView : UserControl
{
    private void OnAutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is DataGridTextColumn column &&
            column.Binding is System.Windows.Data.Binding binding &&
            e.PropertyName is "Quantity" or "TotalQuantity" or "CurrentValue" or "PreviousValue" or "CurrentStock" or "MinStock" or "MaxStock" or "RecommendedStock")
        {
            binding.StringFormat = "0.############################";
            binding.ConverterCulture = System.Globalization.CultureInfo.CurrentCulture;
        }
    }

    public ReportsView()
    {
        InitializeComponent();
    }
}
