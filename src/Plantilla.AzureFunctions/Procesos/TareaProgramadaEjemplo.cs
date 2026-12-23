using Microsoft.Extensions.Logging;
using Microsoft.Xrm.Sdk.Query;

namespace Plantilla.AzureFunctions.Procesos;

/// <summary>
/// Ejemplo de proceso programado (lo que antes era un WebJob "triggered" con Settings.job).
/// Lo dispara <c>TareaDiaria</c> una vez por cada cliente configurado.
/// </summary>
public sealed class TareaProgramadaEjemplo(ILogger<TareaProgramadaEjemplo> logger) : IProceso
{
    public string Nombre => "TareaProgramada";

    public async Task EjecutarAsync(ContextoProceso contexto, CancellationToken cancellationToken)
    {
        // Ejemplo: contar cuentas activas. QueryExpression con paginado si se esperan muchos registros.
        var consulta = new QueryExpression("account")
        {
            ColumnSet = new ColumnSet("accountid"),
            TopCount = 50
        };
        consulta.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

        var resultado = await contexto.Dataverse.RetrieveMultipleAsync(consulta, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Tarea programada para {Cliente}: {Cantidad} cuentas activas (máx. 50)",
            contexto.Cliente, resultado.Entities.Count);
    }
}
