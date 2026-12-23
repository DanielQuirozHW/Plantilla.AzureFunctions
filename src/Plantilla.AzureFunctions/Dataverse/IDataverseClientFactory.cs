using Microsoft.PowerPlatform.Dataverse.Client;

namespace Plantilla.AzureFunctions.Dataverse;

public interface IDataverseClientFactory
{
    /// <summary>
    /// Devuelve un <see cref="ServiceClient"/> listo para el cliente indicado.
    /// Es un clon propio de quien lo pide: usalo con <c>using</c> y no lo compartas entre hilos.
    /// </summary>
    Task<ServiceClient> CrearAsync(string cliente, CancellationToken cancellationToken);
}
