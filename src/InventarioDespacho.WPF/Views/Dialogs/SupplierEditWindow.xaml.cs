using System.Windows;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Views.Dialogs;

public partial class SupplierEditWindow : Window
{
    private readonly ISupplierService _supplierService;
    private readonly SupplierDto? _existingSupplier;

    public SupplierDto? SavedSupplier { get; private set; }

    public SupplierEditWindow(ISupplierService supplierService, SupplierDto? existingSupplier = null)
    {
        InitializeComponent();

        _supplierService = supplierService;
        _existingSupplier = existingSupplier;

        Title = existingSupplier is null ? Strings.Instance.SupplierDialogTitleNew : Strings.Instance.SupplierDialogTitleEdit;

        if (existingSupplier is not null)
        {
            NameTextBox.Text = existingSupplier.Name;
            CompanyNameTextBox.Text = existingSupplier.CompanyName;
            PhoneTextBox.Text = existingSupplier.Phone;
            EmailTextBox.Text = existingSupplier.Email;
            AddressTextBox.Text = existingSupplier.Address;
            NotesTextBox.Text = existingSupplier.Notes;
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        var form = new SupplierFormDto(
            _existingSupplier?.Id,
            NameTextBox.Text,
            string.IsNullOrWhiteSpace(CompanyNameTextBox.Text) ? null : CompanyNameTextBox.Text,
            string.IsNullOrWhiteSpace(PhoneTextBox.Text) ? null : PhoneTextBox.Text,
            string.IsNullOrWhiteSpace(EmailTextBox.Text) ? null : EmailTextBox.Text,
            string.IsNullOrWhiteSpace(AddressTextBox.Text) ? null : AddressTextBox.Text,
            string.IsNullOrWhiteSpace(NotesTextBox.Text) ? null : NotesTextBox.Text);

        var result = _existingSupplier is null
            ? await _supplierService.CreateAsync(form)
            : await _supplierService.UpdateAsync(form);

        if (!result.IsSuccess)
        {
            ErrorTextBlock.Text = result.Error;
            return;
        }

        SavedSupplier = result.Value;
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
