using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Plantilla.AzureFunctions.Procesos;

namespace Plantilla.AzureFunctions.Funciones;

/// <summary>
/// Reemplaza a un WebJob "triggered" con Settings.job.
/// <list type="bullet">
///   <item>Horario: app setting <c>Programacion__TareaDiaria</c>, expresión NCRONTAB de 6 campos
///   (segundo minuto hora día mes día-semana). <b>Siempre en UTC</b>: las 8:00 de Argentina son <c>0 0 11 * * *</c>.</item>
///   <item>Clientes: <c>Programacion__Clientes</c>, separados por coma. Si uno falla, sigue con los demás.</item>
///   <item>Si dos instancias están activas, el runtime garantiza que corra una sola vez (usa un lock en AzureWebJobsStorage).</item>
/// </list>
/// </summary>
public sealed class TareaDiaria(DespachadorProcesos despachador, IConfiguration configuracion, ILogger<TareaDiaria> logger)
{
    private const string Proceso = "TareaProgramada";

    [Function(nameof(TareaDiaria))]
    public async Task Run([TimerTrigger("%Programacion:TareaDiaria%")] TimerInfo timer, CancellationToken cancellationToken)
    {
        if (timer.IsPastDue)
        {
            logger.LogWarning("La ejecución programada llegó tarde (la app estaba detenida o reiniciándose)");
        }

        var clientes = (configuracion["Programacion:Clientes"] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (clientes.Length == 0)
        {
            logger.LogWarning("Programacion:Clientes está vacío; no hay nada para ejecutar");
            return;
        }

        var fallidos = new List<string>();
        foreach (var cliente in clientes)
        {
            try
            {
                await despachador.EjecutarAsync(Proceso, cliente, contextoDataverse: null, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falló {Proceso} para el cliente {Cliente}", Proceso, cliente);
                fallidos.Add(cliente);
            }
        }

        if (fallidos.Count > 0)
        {
            // Se marca la ejecución como fallida para que se vea en el monitor y dispare alertas.
            throw new InvalidOperationException($"{Proceso} falló para: {string.Join(", ", fallidos)}");
        }
    }
}
