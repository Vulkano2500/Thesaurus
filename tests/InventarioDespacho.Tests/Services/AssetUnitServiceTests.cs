using System.IO;
using FluentValidation;
using FluentValidation.Results;
using FluentAssertions;
using InventarioDespacho.Application.Common;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos de AssetUnitService (Features 1-3 del documento de código de
/// barras/fotos/asignación): generación de código secuencial, rechazo de
/// productos sin seguimiento individual, reasignación en un solo paso que
/// cierra el historial anterior, y que un estado no asignable (Dañado,
/// Perdido, etc.) bloquee la asignación.
/// </summary>
public class AssetUnitServiceTests : IDisposable
{
    private readonly Mock<IAssetUnitRepository> _assetUnits = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IPersonRepository> _people = new();
    private readonly Mock<IAssetPhotoStorage> _photoStorage = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<AssetUnitFormDto>> _validator = new();
    private readonly AssetUnitService _service;
    private readonly string _evidencePath = Path.Combine(Path.GetTempPath(), $"custody-test-{Guid.NewGuid():N}.png");

    private readonly string _secondEvidencePath = Path.Combine(Path.GetTempPath(), $"custody-test-{Guid.NewGuid():N}.png");
    private CustodyEvidenceDto Evidence(string condition) => new(condition, new[] { _evidencePath });
    private CustodyEvidenceDto ReturnEvidence(string condition) => new(condition, new[] { _secondEvidencePath });

    public void Dispose()
    {
        File.Delete(_evidencePath);
        File.Delete(_secondEvidencePath);
        GC.SuppressFinalize(this);
    }

    public AssetUnitServiceTests()
    {
        File.WriteAllBytes(_evidencePath, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jM8sAAAAASUVORK5CYII="));
        File.Copy(_evidencePath, _secondEvidencePath);
        _photoStorage.Setup(s => s.SaveAsync(It.IsAny<int>(), It.Is<string>(path => path == _evidencePath || path == _secondEvidencePath), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => $"1/{Guid.NewGuid():N}.png");
        _validator.Setup(v => v.ValidateAsync(It.IsAny<AssetUnitFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _service = new AssetUnitService(
            _assetUnits.Object,
            _products.Object,
            _people.Object,
            _photoStorage.Object,
            _unitOfWork.Object,
            _validator.Object);
    }

    private Product SetupTrackedProduct(int id = 1, bool isActive = true)
    {
        var product = new Product
        {
            Id = id,
            Sku = $"SKU-{id}",
            Name = "Laptop Dell",
            ProductType = ProductType.Reutilizable,
            TrackIndividualUnits = true,
            IsActive = isActive,
            Category = new Category { Name = "Electrónica" },
            BaseUnit = new ProductUnit { Name = "Unidad", Abbreviation = "u" }
        };

        _products.Setup(p => p.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(product);
        return product;
    }

    [Fact]
    public async Task Genera_codigo_secuencial_con_seis_digitos_cuando_no_se_especifica_uno()
    {
        SetupTrackedProduct();
        _assetUnits.Setup(a => a.GetMaxSequentialCodeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(122);

        var result = await _service.CreateAsync(new AssetUnitFormDto(1, null, null));

        result.IsSuccess.Should().BeTrue();
        result.Value.AssetCode.Should().Be("AST-000123");
    }

    [Fact]
    public async Task Rechaza_un_codigo_manual_ya_existente()
    {
        SetupTrackedProduct();
        _assetUnits.Setup(a => a.AssetCodeExistsAsync("AST-000005", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.CreateAsync(new AssetUnitFormDto(1, "AST-000005", null));

        result.IsSuccess.Should().BeFalse();
        _assetUnits.Verify(a => a.AddAsync(It.IsAny<AssetUnit>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Rechaza_crear_una_unidad_para_un_producto_sin_seguimiento_individual()
    {
        var product = new Product
        {
            Id = 2,
            Sku = "SKU-2",
            Name = "Pilas AA",
            ProductType = ProductType.Consumible,
            TrackIndividualUnits = false,
            Category = new Category { Name = "Insumos" },
            BaseUnit = new ProductUnit { Name = "Unidad", Abbreviation = "u" }
        };
        _products.Setup(p => p.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var result = await _service.CreateAsync(new AssetUnitFormDto(2, null, null));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("seguimiento por unidad individual");
    }

    private static AssetUnit AvailableUnit(int id = 1) => new()
    {
        Id = id,
        ProductId = 1,
        AssetCode = "AST-000001",
        Status = AssetStatus.Disponible,
        Product = new Product { Id = 1, Sku = "SKU-1", Name = "Laptop Dell", BaseUnit = new ProductUnit { Name = "Unidad", Abbreviation = "u" } }
    };

    private Person SetupActivePerson(int id, string firstName)
    {
        var person = new Person { Id = id, FirstName = firstName, LastName = "Apellido" };
        _people.Setup(p => p.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(person);
        return person;
    }

    [Fact]
    public async Task Asignar_una_unidad_disponible_crea_un_registro_de_historial_y_la_marca_EnUso()
    {
        var unit = AvailableUnit();
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(10, "Ana");

        var result = await _service.AssignToPersonAsync(1, 10, "Entrega inicial", Evidence("Sem danos"));

        result.IsSuccess.Should().BeTrue();
        unit.Status.Should().Be(AssetStatus.EnUso);
        unit.AssignedPersonId.Should().Be(10);
        unit.AssignmentLogs.Should().ContainSingle(l => l.PersonId == 10 && l.ReturnedAt == null);
        unit.AssignmentLogs.Single().DeliveryCondition.Should().Be("Sem danos");
        unit.Photos.Should().ContainSingle(p => p.IsReturnEvidence == false && p.AssignmentLog == unit.AssignmentLogs.Single());
    }

    [Fact]
    public async Task Reasignar_a_otra_persona_cierra_el_registro_anterior_y_abre_uno_nuevo()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10, AssignedAt = DateTime.Now.AddDays(-30) });

        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(20, "Carlos");

        var result = await _service.AssignToPersonAsync(1, 20, null, Evidence("Bom estado"), ReturnEvidence("Riscos leves"));

        result.IsSuccess.Should().BeTrue();
        unit.AssignedPersonId.Should().Be(20);
        unit.AssignmentLogs.Should().HaveCount(2);
        unit.AssignmentLogs.Single(l => l.PersonId == 10).ReturnedAt.Should().NotBeNull();
        unit.AssignmentLogs.Single(l => l.PersonId == 20).ReturnedAt.Should().BeNull();
        unit.AssignmentLogs.Single(l => l.PersonId == 10).ReturnCondition.Should().Be("Riscos leves");
        unit.AssignmentLogs.Single(l => l.PersonId == 20).DeliveryCondition.Should().Be("Bom estado");
        unit.Photos.Should().HaveCount(2);
        unit.Photos.Should().ContainSingle(p => p.IsReturnEvidence == true && p.AssignmentLog == unit.AssignmentLogs.Single(l => l.PersonId == 10));
        unit.Photos.Should().ContainSingle(p => p.IsReturnEvidence == false && p.AssignmentLog == unit.AssignmentLogs.Single(l => l.PersonId == 20));
        unit.Photos.Select(p => p.FilePath).Should().OnlyHaveUniqueItems();
    }

    [Theory]
    [InlineData(AssetStatus.Danado)]
    [InlineData(AssetStatus.Perdido)]
    [InlineData(AssetStatus.Descartado)]
    [InlineData(AssetStatus.EnReparacion)]
    public async Task No_se_puede_asignar_una_unidad_en_un_estado_no_asignable(AssetStatus status)
    {
        var unit = AvailableUnit();
        unit.Status = status;
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(10, "Ana");

        var result = await _service.AssignToPersonAsync(1, 10, null, Evidence("Bom estado"));

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task No_se_puede_asignar_dos_veces_a_la_misma_persona()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(10, "Ana");

        var result = await _service.AssignToPersonAsync(1, 10, null, Evidence("Bom estado"));

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Devolver_cierra_el_registro_activo_y_deja_la_unidad_disponible()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10, AssignedAt = DateTime.Now.AddDays(-5) });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);

        var result = await _service.ReturnAsync(1, "Devuelto en buen estado", Evidence("Bom estado"));

        result.IsSuccess.Should().BeTrue();
        unit.Status.Should().Be(AssetStatus.Disponible);
        unit.AssignedPersonId.Should().BeNull();
        unit.AssignmentLogs.Single().ReturnedAt.Should().NotBeNull();
        unit.AssignmentLogs.Single().ReturnCondition.Should().Be("Bom estado");
        unit.Photos.Should().ContainSingle(p => p.IsReturnEvidence == true);
    }

    [Fact]
    public async Task No_se_puede_devolver_una_unidad_que_no_esta_asignada()
    {
        var unit = AvailableUnit();
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);

        var result = await _service.ReturnAsync(1, null);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Agregar_una_foto_copia_el_archivo_y_lo_asocia_a_la_unidad()
    {
        // AddPhotoAsync verifica File.Exists antes de guardar (para dar un
        // error claro si el archivo desapareció entre elegirlo en el diálogo y
        // confirmar) — se usa un archivo temporal real en vez de mockear
        // File.Exists, ya que el servicio llama a la API estática directamente.
        var tempFilePath = Path.GetTempFileName();
        try
        {
            var unit = AvailableUnit();
            _assetUnits.Setup(a => a.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
            _photoStorage.Setup(s => s.SaveAsync(1, tempFilePath, It.IsAny<CancellationToken>())).ReturnsAsync("1\\20260101-000000.jpg");
            _photoStorage.Setup(s => s.GetFullPath("1\\20260101-000000.jpg")).Returns("C:\\AppData\\asset-photos\\1\\20260101-000000.jpg");

            var result = await _service.AddPhotoAsync(1, tempFilePath, "Rayón en la tapa");

            result.IsSuccess.Should().BeTrue();
            unit.Photos.Should().ContainSingle(p => p.Notes == "Rayón en la tapa");
        }
        finally
        {
            File.Delete(tempFilePath);
        }
    }

    [Fact]
    public async Task Quitar_una_foto_borra_el_registro_y_el_archivo_fisico()
    {
        var photo = new AssetUnitPhoto { Id = 5, AssetUnitId = 1, FilePath = "1\\foo.jpg" };
        _assetUnits.Setup(a => a.GetPhotoByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(photo);

        var result = await _service.RemovePhotoAsync(5);

        result.IsSuccess.Should().BeTrue();
        _assetUnits.Verify(a => a.RemovePhoto(photo), Times.Once);
        _photoStorage.Verify(s => s.Delete("1\\foo.jpg"), Times.Once);
    }

    [Fact]
    public async Task Eliminar_una_unidad_disponible_la_borra_y_limpia_sus_fotos_fisicas()
    {
        var unit = AvailableUnit();
        unit.Photos.Add(new AssetUnitPhoto { Id = 5, AssetUnitId = 1, FilePath = "1\\foo.jpg" });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);

        var result = await _service.DeleteAsync(1);

        result.IsSuccess.Should().BeTrue();
        _assetUnits.Verify(a => a.Remove(unit), Times.Once);
        _photoStorage.Verify(s => s.Delete("1\\foo.jpg"), Times.Once);
    }

    [Fact]
    public async Task No_se_puede_eliminar_una_unidad_asignada_a_una_persona()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);

        var result = await _service.DeleteAsync(1);

        result.IsSuccess.Should().BeFalse();
        _assetUnits.Verify(a => a.Remove(It.IsAny<AssetUnit>()), Times.Never);
    }

    [Fact]
    public async Task Entrega_sem_evidencia_nao_altera_custodia()
    {
        var unit = AvailableUnit();
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(10, "Ana");
        var result = await _service.AssignToPersonAsync(1, 10, null);
        result.IsSuccess.Should().BeFalse();
        unit.AssignmentLogs.Should().BeEmpty();
        unit.AssignedPersonId.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Transferencia_sem_fotos_de_devolucao_nao_fecha_custodia()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10, AssignedAt = DateTime.Now.AddDays(-1) });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(20, "Carlos");
        var result = await _service.AssignToPersonAsync(1, 20, null, Evidence("Bom estado"));
        result.IsSuccess.Should().BeFalse();
        unit.AssignedPersonId.Should().Be(10);
        unit.AssignmentLogs.Single().ReturnedAt.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Devolucao_sem_evidencia_mantem_custodia()
    {
        var unit = AvailableUnit();
        unit.AssignedPersonId = 10;
        unit.Status = AssetStatus.EnUso;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10 });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        var result = await _service.ReturnAsync(1, null);
        result.IsSuccess.Should().BeFalse();
        unit.AssignmentLogs.Single().ReturnedAt.Should().BeNull();
        unit.AssignedPersonId.Should().Be(10);
    }

    [Fact]
    public async Task Evidencia_confirmada_nao_pode_ser_excluida_nem_exposta_no_portal()
    {
        var photo = new AssetUnitPhoto { Id = 7, AssetUnitId = 1, AssignmentLogId = 3, IsReturnEvidence = false, FilePath = "1/evidence.png" };
        _assetUnits.Setup(a => a.GetPhotoByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(photo);
        (await _service.RemovePhotoAsync(7)).IsSuccess.Should().BeFalse();
        (await _service.GetCatalogPhotoFileAsync(7)).IsSuccess.Should().BeFalse();
        _assetUnits.Verify(a => a.RemovePhoto(It.IsAny<AssetUnitPhoto>()), Times.Never);
        _photoStorage.Verify(s => s.Delete(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Ativo_com_historico_pode_ser_baixado_mas_nao_excluido()
    {
        var unit = AvailableUnit();
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10, ReturnedAt = DateTime.Now });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        (await _service.DeleteAsync(1)).IsSuccess.Should().BeFalse();
        (await _service.RetireAsync(1)).IsSuccess.Should().BeTrue();
        unit.Status.Should().Be(AssetStatus.Descartado);
        unit.RetiredAt.Should().NotBeNull();
        unit.AssignmentLogs.Should().HaveCount(1);
        _assetUnits.Verify(a => a.Remove(It.IsAny<AssetUnit>()), Times.Never);
    }

    [Fact]
    public async Task Falha_ao_copiar_a_segunda_evidencia_nao_fecha_custodia_anterior()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10, AssignedAt = DateTime.Now.AddDays(-1) });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(20, "Carlos");
        _photoStorage.Setup(s => s.SaveAsync(1, _secondEvidencePath, It.IsAny<CancellationToken>())).ReturnsAsync("1/return.png");
        _photoStorage.Setup(s => s.SaveAsync(1, _evidencePath, It.IsAny<CancellationToken>())).ThrowsAsync(new IOException("Falha de cópia simulada"));
        var result = await _service.AssignToPersonAsync(1, 20, null, Evidence("Novo"), ReturnEvidence("Usado"));
        result.IsSuccess.Should().BeFalse();
        unit.AssignedPersonId.Should().Be(10);
        unit.AssignmentLogs.Single().ReturnedAt.Should().BeNull();
        unit.Photos.Should().BeEmpty();
        _photoStorage.Verify(s => s.Delete("1/return.png"), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Transferencia_nao_reutiliza_o_mesmo_arquivo_nos_dois_eventos()
    {
        var unit = AvailableUnit();
        unit.Status = AssetStatus.EnUso;
        unit.AssignedPersonId = 10;
        unit.AssignmentLogs.Add(new AssetAssignmentLog { AssetUnitId = 1, PersonId = 10 });
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(20, "Carlos");
        var result = await _service.AssignToPersonAsync(1, 20, null, Evidence("Entrega"), Evidence("Devolução"));
        result.IsSuccess.Should().BeFalse();
        unit.AssignedPersonId.Should().Be(10);
        unit.Photos.Should().BeEmpty();
    }

    [Fact]
    public async Task Entrega_permite_varias_fotografias_no_mesmo_evento()
    {
        var unit = AvailableUnit();
        _assetUnits.Setup(a => a.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(unit);
        SetupActivePerson(10, "Ana");
        var evidence = new CustodyEvidenceDto("Bom estado", new[] { _evidencePath, _secondEvidencePath });
        (await _service.AssignToPersonAsync(1, 10, null, evidence)).IsSuccess.Should().BeTrue();
        unit.Photos.Should().HaveCount(2);
        unit.Photos.Should().OnlyContain(p => p.IsReturnEvidence == false && p.AssignmentLog == unit.AssignmentLogs.Single());
        unit.Photos.Select(p => p.FilePath).Should().OnlyHaveUniqueItems();
    }
}
