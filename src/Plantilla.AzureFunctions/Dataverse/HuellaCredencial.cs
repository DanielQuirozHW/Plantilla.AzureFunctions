using System.Security.Cryptography;
using System.Text;

namespace Plantilla.AzureFunctions.Dataverse;

/// <summary>
/// Huella corta de una credencial (SHA-256, 16 caracteres hex). Sirve para darse cuenta de que el
/// client secret cambió y hay que crear una conexión nueva, sin guardar el secreto como clave de caché.
/// </summary>
internal static class HuellaCredencial
{
    public static string Calcular(string tenantId, string clientId, string secreto, Uri url)
    {
        var datos = Encoding.UTF8.GetBytes(string.Join('\n', tenantId, clientId, secreto, url.AbsoluteUri));
        try
        {
            return Convert.ToHexString(SHA256.HashData(datos), 0, 8).ToLowerInvariant();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(datos);
        }
    }
}
