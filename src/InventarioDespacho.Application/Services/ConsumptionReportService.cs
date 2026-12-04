using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Interfaces;

namespace InventarioDespacho.Application.Services;

public class ConsumptionReportService : IConsumptionReportService
{
    private readonly IInventoryMovementRepository _movements;
    private readonly IPersonRepository _people;

    public ConsumptionReportService(IInventoryMovementRepository movements, IPersonRepository people)
    {
        _movements = movements;
        _people = people;
    }

    public async Task<PersonConsumptionReportDto> GetPersonReportAsync(
        int personId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var person = await _people.GetByIdAsync(personId, cancellationToken);
        var personName = person is null ? "(persona no encontrada)" : $"{person.FirstName} {person.LastName}";

        var movements = await _movements.GetConsumptionByPersonAsync(personId, from, to, cancellationToken);

        var byProduct = movements
            .GroupBy(m => m.Product)
            .Select(g => new ProductConsumptionDto(
                g.Key.Id,
                g.Key.Name,
                g.Key.Category.Name,
                g.Sum(m => m.Quantity),
                g.First().Unit.Abbreviation,
                g.Count()))
            .OrderByDescending(p => p.MovementCount)
            .ToList();

        return new PersonConsumptionReportDto(personId, personName, from, to, movements.Count, byProduct);
    }

    public async Task<IReadOnlyList<PersonComparisonDto>> GetComparisonAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var movements = await _movements.GetConsumptionInRangeAsync(from, to, cancellationToken);

        return movements
            .Where(m => m.ResponsiblePerson is not null)
            .GroupBy(m => m.ResponsiblePerson!)
            .Select(g => new PersonComparisonDto(g.Key.Id, $"{g.Key.FirstName} {g.Key.LastName}", g.Count()))
            .OrderByDescending(p => p.MovementCount)
            .ToList();
    }
}
