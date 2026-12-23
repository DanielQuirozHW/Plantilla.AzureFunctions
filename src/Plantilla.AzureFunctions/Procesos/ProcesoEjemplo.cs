using Microsoft.Crm.Sdk.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Xrm.Sdk;

namespace Plantilla.AzureFunctions.Procesos;

/// <summary>
/// Ejemplo de proceso disparado desde Dataverse (plugin asíncrono → Service Endpoint → cola → esta Function).
/// Reemplazar por la lógica real y renombrar.
/// </summary>
public sealed class ProcesoEjemplo(ILogger<ProcesoEjemplo> logger) : IProceso
{
    public string Nombre => "Ejemplo";

    public async Task EjecutarAsync(ContextoProceso contexto, CancellationToken cancellationToken)
    {
        var quienSoy = (WhoAmIResponse)await contexto.Dataverse
            .ExecuteAsync(new WhoAmIRequest(), cancellationToken)
            .ConfigureAwait(false);

        var dataverse = contexto.ContextoDataverse;
        logger.LogInformation(
            "Proceso de ejemplo: usuario de aplicación {UsuarioId}, mensaje {Mensaje} sobre {Entidad} {Id}",
            quienSoy.UserId, dataverse?.MessageName, dataverse?.PrimaryEntityName, dataverse?.PrimaryEntityId);

        // Cómo leer el registro que disparó el plugin:
        if (dataverse?.InputParameters.TryGetValue("Target", out var target) == true && target is Entity entidad)
        {
            logger.LogInformation("El Target trae {CantidadAtributos} atributos", entidad.Attributes.Count);
        }

        // Acá va la lógica real. Ejemplo de actualización (idempotente: poner el mismo valor dos veces no rompe nada):
        // var registro = new Entity(dataverse!.PrimaryEntityName, dataverse.PrimaryEntityId) { ["description"] = "Procesado" };
        // await contexto.Dataverse.UpdateAsync(registro, cancellationToken);
    }
}
