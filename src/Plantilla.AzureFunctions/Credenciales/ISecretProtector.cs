namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>
/// Descifra el client secret guardado en la tabla.
/// <para>
/// Es el punto de cambio para la "Parte 2" (endurecer credenciales): una implementación con AES-GCM y clave
/// en Key Vault, o con Always Encrypted, reemplaza a <see cref="LegacyAesSecretProtector"/> registrándola en
/// <c>ServiceCollectionExtensions</c>. Las funciones no se tocan.
/// </para>
/// </summary>
public interface ISecretProtector
{
    string Descifrar(string textoCifrado);
}
