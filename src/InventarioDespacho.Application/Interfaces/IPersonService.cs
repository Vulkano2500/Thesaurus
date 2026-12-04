using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;

namespace InventarioDespacho.Application.Interfaces;

/// <summary>
/// CRUD mínimo de personas. Se adelanta parcialmente desde la Fase 6 porque el
/// registro de consumo (Fase 5) necesita poder seleccionar una persona real, no
/// solo leerlas — el módulo completo con reportes de "consumo por persona" sigue
/// siendo el alcance de la Fase 6.
/// </summary>
public interface IPersonService
{
    Task<IReadOnlyList<PersonDto>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>Todas las personas, activas e inactivas, para el listado de mantenimiento (a diferencia de GetActiveAsync, usado en selectores).</summary>
    Task<IReadOnlyList<PersonDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Result<PersonDto>> CreateAsync(PersonFormDto form, CancellationToken cancellationToken = default);
    Task<Result<PersonDto>> UpdateAsync(PersonFormDto form, CancellationToken cancellationToken = default);
    Task<Result> DeactivateAsync(int id, CancellationToken cancellationToken = default);
    Task<Result> ReactivateAsync(int id, CancellationToken cancellationToken = default);
}
