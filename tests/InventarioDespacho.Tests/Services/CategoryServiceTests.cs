using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Services;
using InventarioDespacho.Domain.Entities;
using InventarioDespacho.Domain.Interfaces;
using Moq;
using Xunit;

namespace InventarioDespacho.Tests.Services;

/// <summary>
/// Casos mínimos que pide la sección 28 para CategoryService: nombre duplicado
/// se rechaza; una categoría con subcategorías o productos activos no se puede
/// desactivar.
/// </summary>
public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IValidator<CategoryFormDto>> _validator = new();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _validator.Setup(v => v.ValidateAsync(It.IsAny<CategoryFormDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _service = new CategoryService(_categories.Object, _unitOfWork.Object, _validator.Object);
    }

    [Fact]
    public async Task Nombre_duplicado_se_rechaza_al_crear()
    {
        _categories.Setup(c => c.NameExistsAsync("Papelería", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.CreateAsync(new CategoryFormDto(null, "Papelería", null, null));

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Papelería");
        _categories.Verify(c => c.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Nombre_duplicado_se_rechaza_al_editar_excluyendo_la_propia_categoria()
    {
        _categories.Setup(c => c.NameExistsAsync("Papelería", 5, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.UpdateAsync(new CategoryFormDto(5, "Papelería", null, null));

        result.IsSuccess.Should().BeFalse();
        _categories.Verify(c => c.NameExistsAsync("Papelería", 5, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task No_se_puede_desactivar_una_categoria_con_subcategorias_activas()
    {
        var category = new Category { Id = 1, Name = "Papelería" };
        _categories.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        _categories.Setup(c => c.HasActiveSubCategoriesAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.DeactivateAsync(1);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("subcategorías activas");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task No_se_puede_desactivar_una_categoria_con_productos_activos()
    {
        var category = new Category { Id = 1, Name = "Papelería" };
        _categories.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        _categories.Setup(c => c.HasActiveSubCategoriesAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _categories.Setup(c => c.HasActiveProductsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _service.DeactivateAsync(1);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("productos activos");
    }

    [Fact]
    public async Task Se_puede_desactivar_una_categoria_sin_subcategorias_ni_productos_activos()
    {
        var category = new Category { Id = 1, Name = "Papelería" };
        _categories.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        _categories.Setup(c => c.HasActiveSubCategoriesAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _categories.Setup(c => c.HasActiveProductsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await _service.DeactivateAsync(1);

        result.IsSuccess.Should().BeTrue();
        category.IsActive.Should().BeFalse();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
