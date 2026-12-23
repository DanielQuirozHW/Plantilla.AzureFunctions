using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Plantilla.AzureFunctions.Credenciales;

namespace Plantilla.AzureFunctions.Tests;

public class LegacyAesSecretProtectorTests
{
    // Clave de prueba inventada; no es ninguna clave real.
    private const string ClaveDePrueba = "clave-de-prueba-solo-para-tests";

    private static LegacyAesSecretProtector Crear(string? clave = ClaveDePrueba) =>
        new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [LegacyAesSecretProtector.NombreClave] = clave })
            .Build());

    [Fact]
    public void Descifra_formato_legacy()
    {
        var cifrado = CifrarLegacy("secreto-123", ClaveDePrueba);
        Assert.Equal("secreto-123", Crear().Descifrar(cifrado));
    }

    [Fact]
    public void Descifra_formato_v2()
    {
        var cifrado = CifrarV2("otro-secreto", ClaveDePrueba);
        Assert.Equal("otro-secreto", Crear().Descifrar(cifrado));
    }

    [Fact]
    public void Con_otra_clave_falla_sin_mostrar_el_valor()
    {
        var cifrado = CifrarLegacy("secreto-123", "una-clave-totalmente-distinta-xx");
        var ex = Assert.Throws<CryptographicException>(() => Crear().Descifrar(cifrado));
        Assert.DoesNotContain("secreto-123", ex.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sin_clave_maestra_no_arranca(string? clave)
    {
        Assert.Throws<InvalidOperationException>(() => Crear(clave));
    }

    // ── Cifrado con el mismo formato que usan HWAPortales / US21 (solo para generar datos de prueba) ──

    private static string CifrarLegacy(string texto, string claveMaestra)
    {
        var clave = new byte[32];
        var bytesClave = Encoding.UTF8.GetBytes(claveMaestra);
        Buffer.BlockCopy(bytesClave, 0, clave, 0, Math.Min(bytesClave.Length, 32));

        using var aes = Aes.Create();
        aes.Key = clave;
        var iv = RandomNumberGenerator.GetBytes(16);
        var cifrado = aes.EncryptCbc(Encoding.UTF8.GetBytes(texto), iv);
        return Convert.ToBase64String([.. iv, .. cifrado]);
    }

    private static string CifrarV2(string texto, string claveMaestra)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        var clave = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(claveMaestra), sal, 600_000, HashAlgorithmName.SHA256, 32);

        using var aes = Aes.Create();
        aes.Key = clave;
        var iv = RandomNumberGenerator.GetBytes(16);
        var cifrado = aes.EncryptCbc(Encoding.UTF8.GetBytes(texto), iv);
        return "v2:" + Convert.ToBase64String([.. sal, .. iv, .. cifrado]);
    }
}
