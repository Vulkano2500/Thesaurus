using System.Windows;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.WPF.Localization;

namespace InventarioDespacho.WPF.Views.Dialogs;

/// <summary>
/// Alta/edición mínima de persona. Se adelanta desde la Fase 6 solo lo necesario
/// para poder probar el registro de consumo (Fase 5) sin depender de insertar
/// filas a mano en la base de datos. La pantalla completa de Personas (con
/// "consumo por persona") llega en la Fase 6.
/// </summary>
public partial class PersonEditWindow : Window
{
    private readonly IPersonService _personService;
    private readonly PersonDto? _existingPerson;

    /// <summary>Persona recién creada, para que quien abrió el diálogo pueda preseleccionarla.</summary>
    public PersonDto? CreatedPerson { get; private set; }

    public PersonEditWindow(IPersonService personService, PersonDto? existingPerson = null)
    {
        InitializeComponent();

        _personService = personService;
        _existingPerson = existingPerson;

        Title = existingPerson is null ? Strings.Instance.PersonDialogTitleNew : Strings.Instance.PersonDialogTitleEdit;

        if (existingPerson is not null)
        {
            FirstNameTextBox.Text = existingPerson.FirstName;
            LastNameTextBox.Text = existingPerson.LastName;
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        var form = new PersonFormDto(_existingPerson?.Id, FirstNameTextBox.Text, LastNameTextBox.Text);

        var result = _existingPerson is null
            ? await _personService.CreateAsync(form)
            : await _personService.UpdateAsync(form);

        if (!result.IsSuccess)
        {
            ErrorTextBlock.Text = result.Error;
            return;
        }

        CreatedPerson = result.Value;
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
