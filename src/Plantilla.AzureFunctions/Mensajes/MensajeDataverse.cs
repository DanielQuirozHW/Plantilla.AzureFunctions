using Microsoft.Xrm.Sdk;

namespace Plantilla.AzureFunctions.Mensajes;

/// <summary>
/// Lo que llega por la cola desde Dataverse, ya interpretado.
/// </summary>
/// <param name="Proceso">Qué proceso correr (lo pone el plugin en la variable compartida <c>humanware.proceso</c>).</param>
/// <param name="Cliente">Clave de la tabla de credenciales (variable compartida <c>humanware.cliente</c>).</param>
/// <param name="Contexto">El contexto de ejecución completo: entidad, mensaje, usuario, imágenes, etc.</param>
public sealed record MensajeDataverse(string Proceso, string Cliente, RemoteExecutionContext Contexto);
