using CommunityToolkit.Mvvm.ComponentModel;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Domain.Enums;

namespace InventarioDespacho.WPF.ViewModels;

/// <summary>
/// Envoltorio de UI sobre <see cref="AssetUnitDto"/> que agrega un checkbox de
/// "seleccionada para imprimir" (Feature 1 — imprimir varias etiquetas a la
/// vez). Vive en la capa WPF y no en el DTO de Application a propósito: el DTO
/// es un modelo de lectura inmutable que representa el estado real de la
/// unidad; "está tildada en esta pantalla ahora mismo" es un estado de UI
/// efímero que no tiene ningún significado fuera de esta ventana.
/// </summary>
public partial class AssetUnitRow : ObservableObject
{
    public AssetUnitDto Dto { get; }

    [ObservableProperty]
    private bool _isSelectedForPrint;

    public AssetUnitRow(AssetUnitDto dto)
    {
        Dto = dto;
    }

    public int Id => Dto.Id;
    public string AssetCode => Dto.AssetCode;
    public AssetStatus Status => Dto.Status;
    public string? AssignedPersonName => Dto.AssignedPersonName;
    public string? Notes => Dto.Notes;
    public DateTime UpdatedAt => Dto.UpdatedAt;
    public int PhotoCount => Dto.PhotoCount;
}
