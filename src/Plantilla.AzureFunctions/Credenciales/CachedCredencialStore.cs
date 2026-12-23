using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Plantilla.AzureFunctions.Configuracion;

namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>
/// Guarda en memoria las filas leídas (con el secreto CIFRADO) para no ir a SQL en cada mensaje.
/// No guarda "cliente inexistente": así un cliente recién cargado se ve en la próxima lectura.
/// </summary>
internal sealed class CachedCredencialStore(
    ICredencialStore interno,
    IMemoryCache cache,
    IOptions<CredencialesOptions> options) : ICredencialStore
{
    private readonly TimeSpan _duracion = TimeSpan.FromSeconds(options.Value.CacheSegundos);

    public async Task<CredencialDataverse?> ObtenerAsync(string cliente, CancellationToken cancellationToken)
    {
        if (_duracion <= TimeSpan.Zero)
        {
            return await interno.ObtenerAsync(cliente, cancellationToken).ConfigureAwait(false);
        }

        var clave = $"credencial:{cliente.ToUpperInvariant()}";
        if (cache.TryGetValue(clave, out CredencialDataverse? enCache) && enCache is not null)
        {
            return enCache;
        }

        var credencial = await interno.ObtenerAsync(cliente, cancellationToken).ConfigureAwait(false);
        if (credencial is not null)
        {
            cache.Set(clave, credencial, _duracion);
        }

        return credencial;
    }
}
