using Plantilla.AzureFunctions.Credenciales;
using Plantilla.AzureFunctions.Dataverse;

namespace Plantilla.AzureFunctions.Tests;

public class SqlCredencialStoreTests
{
    [Theory]
    [InlineData("Credenciales", "[Credenciales]")]
    [InlineData("dbo.Credenciales", "[dbo].[Credenciales]")]
    public void Arma_la_consulta_con_el_cliente_como_parametro(string tabla, string esperado)
    {
        var consulta = SqlCredencialStore.ConstruirConsulta(tabla);
        Assert.Contains($"FROM {esperado}", consulta, StringComparison.Ordinal);
        Assert.Contains("[Cliente] = @cliente", consulta, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Credenciales; DROP TABLE x")]
    [InlineData("dbo.Cred]--")]
    [InlineData("a.b.c")]
    [InlineData(".Credenciales")]
    public void Rechaza_nombres_de_tabla_peligrosos(string tabla)
    {
        Assert.Throws<ArgumentException>(() => SqlCredencialStore.ConstruirConsulta(tabla));
    }

    [Fact]
    public void La_huella_cambia_si_cambia_el_secreto_y_no_lo_contiene()
    {
        var url = new Uri("https://ejemplo.crm2.dynamics.com");
        var a = HuellaCredencial.Calcular("tenant", "app", "secreto-uno", url);
        var b = HuellaCredencial.Calcular("tenant", "app", "secreto-dos", url);

        Assert.NotEqual(a, b);
        Assert.Equal(16, a.Length);
        Assert.DoesNotContain("secreto", a, StringComparison.Ordinal);
    }

    [Fact]
    public void ToString_de_la_credencial_no_muestra_el_secreto()
    {
        var credencial = new CredencialDataverse("cliente", new Uri("https://x.crm.dynamics.com"), "app", "tenant", "VALOR-CIFRADO");
        Assert.DoesNotContain("VALOR-CIFRADO", credencial.ToString(), StringComparison.Ordinal);
    }
}
