using System.IO;
using FluentAssertions;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Application.Validators;
using InventarioDespacho.Infrastructure.Data;
using InventarioDespacho.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

public class CustodyMigrationTests
{
    [Fact]
    public async Task Migracao_preserva_custodia_antiga_e_persiste_novas_evidencias_separadas()
    {
        using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var context = new AppDbContext(options);
        var migrator = context.GetService<IMigrator>();
        migrator.Migrate("20260831114404_AddProductPresentation");
        context.Database.ExecuteSqlRaw("""
            INSERT INTO People (Id, FirstName, LastName, IsActive, CreatedAt) VALUES
            (101, 'Joao', 'Silva', 1, '2026-08-01 08:00:00'), (102, 'Maria', 'Lima', 1, '2026-08-01 08:00:00');
            INSERT INTO Products (Id, Sku, Name, CategoryId, BaseUnitId, ProductType, TrackIndividualUnits, MinStock, RecommendedStock, MaxStock, CurrentPrice, IsActive, CreatedAt, UpdatedAt)
            VALUES (101, 'TEST-CUSTODY', 'Impressora', 1, 1, 1, 1, '0', '0', '0', '0', 1, '2026-08-01 08:00:00', '2026-08-01 08:00:00');
            INSERT INTO AssetUnits (Id, ProductId, AssetCode, Status, AssignedPersonId, UpdatedAt)
            VALUES (101, 101, 'AST-TEST-CUSTODY', 1, 101, '2026-08-02 09:00:00');
            INSERT INTO AssetAssignmentLogs (Id, AssetUnitId, PersonId, AssignedAt, Notes)
            VALUES (101, 101, 101, '2026-08-02 09:00:00', 'Entrega original');
            INSERT INTO AssetUnitPhotos (Id, AssetUnitId, FilePath, TakenAt)
            VALUES (101, 101, '101/legacy.jpg', '2026-08-02 10:00:00');
            """);
        migrator.Migrate();
        context.Database.HasPendingModelChanges().Should().BeFalse();
        var oldLog = await context.AssetAssignmentLogs.SingleAsync();
        oldLog.AssignedAt.Should().Be(new DateTime(2026, 8, 2, 9, 0, 0));
        oldLog.Notes.Should().Be("Entrega original");
        oldLog.ReturnedAt.Should().BeNull();
        oldLog.DeliveryCondition.Should().BeNull();
        (await context.AssetUnitPhotos.SingleAsync()).AssignmentLogId.Should().BeNull();
        context.ChangeTracker.Clear();

        var returnPath = Path.Combine(Path.GetTempPath(), $"return-{Guid.NewGuid():N}.png");
        var deliveryPath = Path.Combine(Path.GetTempPath(), $"delivery-{Guid.NewGuid():N}.png");
        var data = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jM8sAAAAASUVORK5CYII=");
        try
        {
            File.WriteAllBytes(returnPath, data);
            File.WriteAllBytes(deliveryPath, data);
            var storage = new Mock<IAssetPhotoStorage>();
            storage.Setup(s => s.SaveAsync(101, returnPath, It.IsAny<CancellationToken>())).ReturnsAsync("101/return.png");
            storage.Setup(s => s.SaveAsync(101, deliveryPath, It.IsAny<CancellationToken>())).ReturnsAsync("101/delivery.png");
            storage.Setup(s => s.GetFullPath(It.IsAny<string>())).Returns((string path) => path);
            var service = new AssetUnitService(new AssetUnitRepository(context), new ProductRepository(context),
                new PersonRepository(context), storage.Object, new UnitOfWork(context), new AssetUnitFormValidator());
            var result = await service.AssignToPersonAsync(101, 102, null,
                new CustodyEvidenceDto("Entrega nova", new[] { deliveryPath }),
                new CustodyEvidenceDto("Devolução anterior", new[] { returnPath }));
            result.IsSuccess.Should().BeTrue(result.Error ?? string.Empty);
            context.ChangeTracker.Clear();
            var unit = await new AssetUnitRepository(context).GetByIdWithDetailsAsync(101)
                ?? throw new InvalidOperationException("O ativo deveria continuar disponível após a transferência.");
            unit.AssignedPersonId.Should().Be(102);
            unit.AssignmentLogs.Should().HaveCount(2);
            var returned = unit.AssignmentLogs.Single(l => l.Id == 101);
            var delivered = unit.AssignmentLogs.Single(l => l.PersonId == 102);
            returned.ReturnCondition.Should().Be("Devolução anterior");
            returned.ReturnedAt.Should().NotBeNull();
            delivered.DeliveryCondition.Should().Be("Entrega nova");
            delivered.ReturnedAt.Should().BeNull();
            delivered.CustodianName.Should().Be("Maria Lima");
            unit.Photos.Should().HaveCount(3);
            unit.Photos.Should().ContainSingle(p => p.AssignmentLogId == returned.Id && p.IsReturnEvidence == true);
            unit.Photos.Should().ContainSingle(p => p.AssignmentLogId == delivered.Id && p.IsReturnEvidence == false);
            var detail = await service.GetDetailAsync(101);
            detail.IsSuccess.Should().BeTrue();
            detail.Value.Timeline.Should().HaveCount(3);
            detail.Value.Timeline.First().Photos.Should().ContainSingle(p => p.FilePath == "101/delivery.png");
            (await service.DeleteAsync(101)).IsSuccess.Should().BeFalse();
            var evidence = unit.Photos.Single(p => p.AssignmentLogId == delivered.Id);
            (await service.RemovePhotoAsync(evidence.Id)).IsSuccess.Should().BeFalse();
            (await service.GetCatalogPhotoFileAsync(evidence.Id)).IsSuccess.Should().BeFalse();
            var portal = await service.GetCatalogEntryAsync(unit.AssetCode);
            portal.IsSuccess.Should().BeTrue();
            portal.Value.Photos.Should().ContainSingle(p => p.Id == 101);
        }
        finally
        {
            File.Delete(returnPath);
            File.Delete(deliveryPath);
        }
    }
}
