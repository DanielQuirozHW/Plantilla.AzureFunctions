using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using Microsoft.Xrm.Sdk;

namespace Plantilla.AzureFunctions.Mensajes;

/// <summary>
/// Interpreta el cuerpo que manda un Service Endpoint de Dataverse registrado con
/// <b>Formato de mensaje = JSON</b> (un <see cref="RemoteExecutionContext"/> serializado con DataContract).
/// </summary>
public static class LectorMensajeDataverse
{
    public const string VariableProceso = "humanware.proceso";
    public const string VariableCliente = "humanware.cliente";

    private static readonly DataContractJsonSerializer Serializador = new(typeof(RemoteExecutionContext));

    /// <param name="cuerpo">Cuerpo del mensaje de Service Bus.</param>
    /// <param name="clientePorDefecto">Se usa si el mensaje no trae <c>humanware.cliente</c>.</param>
    public static MensajeDataverse Leer(BinaryData cuerpo, string? clientePorDefecto)
    {
        RemoteExecutionContext contexto;
        try
        {
            using var flujo = cuerpo.ToStream();
            contexto = Serializador.ReadObject(flujo) as RemoteExecutionContext
                ?? throw new MensajeInvalidoException("El mensaje no contiene un contexto de ejecución de Dataverse.");
        }
        catch (Exception ex) when (ex is SerializationException or System.Xml.XmlException or InvalidCastException or FormatException)
        {
            throw new MensajeInvalidoException(
                "El mensaje no es un RemoteExecutionContext en JSON. Revisá que el Service Endpoint tenga formato JSON.", ex);
        }

        var proceso = LeerVariable(contexto, VariableProceso)
            ?? throw new MensajeInvalidoException($"El mensaje no trae la variable compartida '{VariableProceso}'.");

        var cliente = LeerVariable(contexto, VariableCliente) ?? clientePorDefecto;
        if (string.IsNullOrWhiteSpace(cliente))
        {
            throw new MensajeInvalidoException(
                $"El mensaje no trae '{VariableCliente}' y no hay Credenciales:ClientePorDefecto configurado.");
        }

        return new MensajeDataverse(proceso, cliente, contexto);
    }

    /// <summary>Busca la variable en el contexto y en los contextos padre (cuando el plugin corre anidado).</summary>
    private static string? LeerVariable(IExecutionContext? contexto, string nombre)
    {
        for (var actual = contexto; actual is not null; actual = (actual as RemoteExecutionContext)?.ParentContext)
        {
            if (actual.SharedVariables.TryGetValue(nombre, out var valor) && valor is string texto && !string.IsNullOrWhiteSpace(texto))
            {
                return texto;
            }
        }

        return null;
    }
}
