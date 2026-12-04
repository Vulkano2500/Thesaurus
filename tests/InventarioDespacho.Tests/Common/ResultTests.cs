using FluentAssertions;
using InventarioDespacho.Application.Common;
using Xunit;

namespace InventarioDespacho.Tests.Common;

/// <summary>
/// La lógica crítica real (cálculo de stock, predicción, variación %...) se prueba
/// a partir de la Fase 4 en adelante, cuando existan los Services correspondientes.
/// Esta prueba solo confirma que el tipo base <see cref="Result{T}"/>, que todos
/// esos Services van a usar, se comporta como se espera.
/// </summary>
public class ResultTests
{
    [Fact]
    public void Success_debe_exponer_el_valor()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_debe_exponer_el_mensaje_de_error()
    {
        var result = Result.Failure<int>("Stock insuficiente.");

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Stock insuficiente.");
    }

    [Fact]
    public void Acceder_a_Value_en_un_resultado_fallido_debe_lanzar()
    {
        var result = Result.Failure<int>("Producto inactivo.");

        var act = () => result.Value;

        act.Should().Throw<InvalidOperationException>();
    }
}
