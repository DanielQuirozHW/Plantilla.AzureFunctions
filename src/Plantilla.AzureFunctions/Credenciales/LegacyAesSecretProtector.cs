using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>
/// Descifra el formato que ya usan HWAPortales y API.Web.US21 en la tabla compartida (SOLO LECTURA).
/// <list type="bullet">
///   <item><b>legacy</b>: <c>base64(iv[16] || ciphertext)</c>, AES-256-CBC, clave = bytes UTF-8 de la clave
///   maestra copiados en 32 bytes (rellenados con ceros o truncados).</item>
///   <item><b>v2</b>: <c>"v2:" + base64(salt[16] || iv[16] || ciphertext)</c>, clave derivada con
///   PBKDF2-HMAC-SHA256 de 600.000 iteraciones.</item>
/// </list>
/// <para>
/// La clave maestra sale de <c>ENCRYPTION_MASTER_KEY</c>. En Azure se carga como referencia a Key Vault
/// (<c>@Microsoft.KeyVault(SecretUri=...)</c>), nunca como texto en los app settings ni en el repo.
/// Sin clave la app no arranca.
/// </para>
/// <para>
/// Limitación conocida: CBC no detecta si alguien modificó el valor cifrado. Por eso este formato
/// se reemplaza en la Parte 2; ver <see cref="ISecretProtector"/>.
/// </para>
/// </summary>
internal sealed class LegacyAesSecretProtector : ISecretProtector
{
    internal const string NombreClave = "ENCRYPTION_MASTER_KEY";
    private const string PrefijoV2 = "v2:";
    private const int TamSal = 16;
    private const int TamIv = 16;
    private const int TamClave = 32;
    private const int IteracionesPbkdf2 = 600_000;

    private readonly byte[] _claveMaestra;
    private readonly byte[] _claveLegacy;
    private readonly ConcurrentDictionary<string, byte[]> _clavesV2 = new();

    public LegacyAesSecretProtector(IConfiguration configuration)
    {
        var clave = configuration[NombreClave];
        if (string.IsNullOrWhiteSpace(clave))
        {
            throw new InvalidOperationException(
                $"{NombreClave} no está configurada. En Azure cargala como referencia a Key Vault; " +
                "en local, en local.settings.json (que no se commitea).");
        }

        _claveMaestra = Encoding.UTF8.GetBytes(clave);
        _claveLegacy = new byte[TamClave];
        Buffer.BlockCopy(_claveMaestra, 0, _claveLegacy, 0, Math.Min(_claveMaestra.Length, TamClave));
    }

    public string Descifrar(string textoCifrado)
    {
        ArgumentException.ThrowIfNullOrEmpty(textoCifrado);

        try
        {
            return textoCifrado.StartsWith(PrefijoV2, StringComparison.Ordinal)
                ? DescifrarV2(Convert.FromBase64String(textoCifrado[PrefijoV2.Length..]))
                : DescifrarLegacy(Convert.FromBase64String(textoCifrado));
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            // El mensaje no incluye el valor: solo dice que no se pudo descifrar.
            throw new CryptographicException("No se pudo descifrar el secreto. ¿Clave maestra distinta o valor dañado?", ex);
        }
    }

    private string DescifrarLegacy(byte[] datos)
    {
        if (datos.Length <= TamIv)
        {
            throw new FormatException("Valor cifrado demasiado corto.");
        }

        return Descifrar(_claveLegacy, datos.AsSpan(0, TamIv), datos.AsSpan(TamIv));
    }

    private string DescifrarV2(byte[] datos)
    {
        if (datos.Length <= TamSal + TamIv)
        {
            throw new FormatException("Valor cifrado demasiado corto.");
        }

        var sal = datos.AsSpan(0, TamSal).ToArray();
        var clave = _clavesV2.GetOrAdd(Convert.ToBase64String(sal), _ =>
            Rfc2898DeriveBytes.Pbkdf2(_claveMaestra, sal, IteracionesPbkdf2, HashAlgorithmName.SHA256, TamClave));

        return Descifrar(clave, datos.AsSpan(TamSal, TamIv), datos.AsSpan(TamSal + TamIv));
    }

    private static string Descifrar(byte[] clave, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> cifrado)
    {
        using var aes = Aes.Create();
        aes.Key = clave;
        var plano = aes.DecryptCbc(cifrado, iv, PaddingMode.PKCS7);
        return Encoding.UTF8.GetString(plano);
    }
}
