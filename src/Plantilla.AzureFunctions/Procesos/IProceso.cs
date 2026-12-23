using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;

namespace Plantilla.AzureFunctions.Procesos;

/// <summary>
/// Un proceso de negocio. Reemplaza a cada WebJob: la lógica va acá y la Function solo la dispara.
/// <para>
/// Importante: Service Bus entrega "al menos una vez". Un mismo mensaje puede llegar dos veces
/// (por ejemplo si se corta la conexión justo al terminar), así que el proceso tiene que poder repetirse
/// sin efectos dobles: verificar antes de crear, usar claves alternativas, Upsert, etc.
/// </para>
/// </summary>
public interface IProceso
{
    /// <summary>Nombre con el que se elige el proceso (el valor de <c>humanware.proceso</c>).</summary>
    string Nombre { get; }

    Task EjecutarAsync(ContextoProceso contexto, CancellationToken cancellationToken);
}

/// <param name="Cliente">Cliente (clave de la tabla de credenciales).</param>
/// <param name="Dataverse">Conexión ya autenticada al Dataverse del cliente.</param>
/// <param name="ContextoDataverse">Contexto del plugin que originó el mensaje; <c>null</c> si lo disparó un timer.</param>
public sealed record ContextoProceso(string Cliente, ServiceClient Dataverse, RemoteExecutionContext? ContextoDataverse);
