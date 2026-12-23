namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>
/// Una fila de la tabla de credenciales. El secreto queda CIFRADO: se descifra recién cuando se va a usar
/// y nunca se guarda descifrado en caché ni se escribe en logs.
/// </summary>
public sealed record CredencialDataverse(
    string Cliente,
    Uri Url,
    string ClientId,
    string TenantId,
    string ClientSecretCifrado)
{
    // Un record imprime todas sus propiedades en ToString(); se sobrescribe para que el secreto
    // (aunque esté cifrado) nunca termine en un log por accidente.
    public override string ToString() => $"CredencialDataverse {{ Cliente = {Cliente}, Url = {Url} }}";
}
