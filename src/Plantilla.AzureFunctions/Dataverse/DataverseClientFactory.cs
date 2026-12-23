using Microsoft.Extensions.Logging;
using Microsoft.Identity.Client;
using Microsoft.PowerPlatform.Dataverse.Client;
using Plantilla.AzureFunctions.Credenciales;

namespace Plantilla.AzureFunctions.Dataverse;

/// <summary>
/// Crea un <see cref="ServiceClient"/> por cliente y lo reutiliza.
/// <list type="bullet">
///   <item>El token lo pide MSAL (client credentials) y lo cachea hasta que vence.</item>
///   <item>Si en la tabla cambia el client secret, la huella cambia y se arma una conexión nueva
///   (a lo sumo después de <c>Credenciales:CacheSegundos</c>).</item>
///   <item>Cada llamada devuelve un <see cref="ServiceClient.Clone()"/>, que es la forma recomendada de
///   usar ServiceClient desde varios hilos a la vez (Service Bus procesa mensajes en paralelo).</item>
/// </list>
/// </summary>
internal sealed class DataverseClientFactory(
    ICredencialStore credenciales,
    ISecretProtector protector,
    ILoggerFactory loggerFactory) : IDataverseClientFactory, IDisposable
{
    private sealed record Entrada(string Huella, ServiceClient Base);

    private readonly Dictionary<string, Entrada> _conexiones = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _candado = new(1, 1);
    private readonly ILogger _logger = loggerFactory.CreateLogger<DataverseClientFactory>();

    public async Task<ServiceClient> CrearAsync(string cliente, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cliente);

        var credencial = await credenciales.ObtenerAsync(cliente, cancellationToken).ConfigureAwait(false)
            ?? throw new CredencialNoEncontradaException(cliente);

        var secreto = protector.Descifrar(credencial.ClientSecretCifrado);
        var huella = HuellaCredencial.Calcular(credencial.TenantId, credencial.ClientId, secreto, credencial.Url);

        await _candado.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_conexiones.TryGetValue(cliente, out var entrada) || entrada.Huella != huella)
            {
                if (entrada is not null)
                {
                    // No se hace Dispose de la conexión vieja: puede haber clones en uso.
                    _logger.LogInformation("La credencial del cliente {Cliente} cambió; se crea una conexión nueva", cliente);
                }

                entrada = new Entrada(huella, Conectar(credencial, secreto));
                _conexiones[cliente] = entrada;
            }

            return entrada.Base.Clone();
        }
        finally
        {
            _candado.Release();
        }
    }

    private ServiceClient Conectar(CredencialDataverse credencial, string secreto)
    {
        var msal = ConfidentialClientApplicationBuilder.Create(credencial.ClientId)
            .WithClientSecret(secreto)
            .WithAuthority(AzureCloudInstance.AzurePublic, credencial.TenantId)
            .Build();

        string[] alcance = [$"{credencial.Url.GetLeftPart(UriPartial.Authority)}/.default"];

        var servicio = new ServiceClient(
            credencial.Url,
            async _ =>
            {
                var resultado = await msal.AcquireTokenForClient(alcance).ExecuteAsync().ConfigureAwait(false);
                return resultado.AccessToken;
            },
            useUniqueInstance: true,
            logger: loggerFactory.CreateLogger<ServiceClient>());

        if (!servicio.IsReady)
        {
            var error = servicio.LastError;
            var causa = servicio.LastException;
            servicio.Dispose();
            throw new InvalidOperationException(
                $"No se pudo conectar a Dataverse para el cliente '{credencial.Cliente}': {error}", causa);
        }

        _logger.LogInformation("Conectado a Dataverse: cliente {Cliente}, organización {Organizacion}",
            credencial.Cliente, servicio.ConnectedOrgFriendlyName);
        return servicio;
    }

    public void Dispose()
    {
        foreach (var entrada in _conexiones.Values)
        {
            entrada.Base.Dispose();
        }

        _conexiones.Clear();
        _candado.Dispose();
    }
}
