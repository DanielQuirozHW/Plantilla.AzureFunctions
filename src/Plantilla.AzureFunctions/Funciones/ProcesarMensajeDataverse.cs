using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Plantilla.AzureFunctions.Configuracion;
using Plantilla.AzureFunctions.Dataverse;
using Plantilla.AzureFunctions.Mensajes;
using Plantilla.AzureFunctions.Procesos;

namespace Plantilla.AzureFunctions.Funciones;

/// <summary>
/// Reemplaza al WebJob continuo que escuchaba la cola. No consume nada mientras no hay mensajes.
/// <list type="bullet">
///   <item>Conexión: <c>ServiceBus__fullyQualifiedNamespace</c> con identidad administrada (sin claves SAS).</item>
///   <item>Cola: app setting <c>Mensajes__Cola</c>.</item>
///   <item>Si el proceso falla, el mensaje se devuelve a la cola y se reintenta; al llegar al
///   "Max delivery count" de la cola (10 por defecto) pasa solo a dead-letter.</item>
///   <item>Si el mensaje es inválido (formato, proceso inexistente, cliente sin credencial), va directo a dead-letter.</item>
/// </list>
/// </summary>
public sealed class ProcesarMensajeDataverse(
    DespachadorProcesos despachador,
    IOptions<CredencialesOptions> opciones,
    ILogger<ProcesarMensajeDataverse> logger)
{
    [Function(nameof(ProcesarMensajeDataverse))]
    public async Task Run(
        [ServiceBusTrigger("%Mensajes:Cola%", Connection = "ServiceBus", AutoCompleteMessages = false)]
        ServiceBusReceivedMessage mensaje,
        ServiceBusMessageActions acciones,
        CancellationToken cancellationToken)
    {
        MensajeDataverse leido;
        try
        {
            leido = LectorMensajeDataverse.Leer(mensaje.Body, opciones.Value.ClientePorDefecto);
        }
        catch (MensajeInvalidoException ex)
        {
            await MandarADeadLetterAsync(acciones, mensaje, ex, cancellationToken).ConfigureAwait(false);
            return;
        }

        logger.LogInformation("Mensaje {MessageId} (intento {Intento}): proceso {Proceso}, cliente {Cliente}",
            mensaje.MessageId, mensaje.DeliveryCount, leido.Proceso, leido.Cliente);

        try
        {
            await despachador.EjecutarAsync(leido.Proceso, leido.Cliente, leido.Contexto, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is MensajeInvalidoException or CredencialNoEncontradaException)
        {
            await MandarADeadLetterAsync(acciones, mensaje, ex, cancellationToken).ConfigureAwait(false);
            return;
        }
        catch (Exception ex)
        {
            // Error transitorio o de negocio: se devuelve el mensaje para reintentar y se marca la ejecución como fallida.
            logger.LogError(ex, "Falló el mensaje {MessageId} (intento {Intento})", mensaje.MessageId, mensaje.DeliveryCount);
            await acciones.AbandonMessageAsync(mensaje, cancellationToken: CancellationToken.None).ConfigureAwait(false);
            throw;
        }

        await acciones.CompleteMessageAsync(mensaje, CancellationToken.None).ConfigureAwait(false);
    }

    private async Task MandarADeadLetterAsync(
        ServiceBusMessageActions acciones, ServiceBusReceivedMessage mensaje, Exception ex, CancellationToken cancellationToken)
    {
        logger.LogError(ex, "Mensaje {MessageId} inválido; se manda a dead-letter", mensaje.MessageId);
        await acciones.DeadLetterMessageAsync(
            mensaje,
            deadLetterReason: ex.GetType().Name,
            deadLetterErrorDescription: Recortar(ex.Message, 1000),
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private static string Recortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..maximo];
}
