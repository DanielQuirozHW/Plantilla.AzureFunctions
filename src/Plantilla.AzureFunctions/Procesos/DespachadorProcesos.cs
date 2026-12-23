using Microsoft.Extensions.Logging;
using Microsoft.Xrm.Sdk;
using Plantilla.AzureFunctions.Dataverse;
using Plantilla.AzureFunctions.Mensajes;

namespace Plantilla.AzureFunctions.Procesos;

/// <summary>
/// Elige el proceso por nombre, consigue la conexión al Dataverse del cliente y lo ejecuta.
/// </summary>
public sealed class DespachadorProcesos
{
    private readonly IReadOnlyDictionary<string, IProceso> _procesos;
    private readonly IDataverseClientFactory _dataverse;
    private readonly ILogger<DespachadorProcesos> _logger;

    public DespachadorProcesos(IEnumerable<IProceso> procesos, IDataverseClientFactory dataverse, ILogger<DespachadorProcesos> logger)
    {
        var porNombre = new Dictionary<string, IProceso>(StringComparer.OrdinalIgnoreCase);
        foreach (var proceso in procesos)
        {
            if (!porNombre.TryAdd(proceso.Nombre, proceso))
            {
                throw new InvalidOperationException($"Hay dos procesos registrados con el nombre '{proceso.Nombre}'.");
            }
        }

        _procesos = porNombre;
        _dataverse = dataverse;
        _logger = logger;
    }

    public bool Existe(string nombre) => _procesos.ContainsKey(nombre);

    public async Task EjecutarAsync(string nombre, string cliente, RemoteExecutionContext? contextoDataverse, CancellationToken cancellationToken)
    {
        if (!_procesos.TryGetValue(nombre, out var proceso))
        {
            throw new MensajeInvalidoException($"No hay ningún proceso registrado con el nombre '{nombre}'.");
        }

        using var alcance = _logger.BeginScope(new Dictionary<string, object>
        {
            ["Proceso"] = nombre,
            ["Cliente"] = cliente,
            ["CorrelationId"] = contextoDataverse?.CorrelationId ?? Guid.Empty
        });

        using var servicio = await _dataverse.CrearAsync(cliente, cancellationToken).ConfigureAwait(false);
        await proceso.EjecutarAsync(new ContextoProceso(cliente, servicio, contextoDataverse), cancellationToken).ConfigureAwait(false);
    }
}
