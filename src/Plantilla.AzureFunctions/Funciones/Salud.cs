using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace Plantilla.AzureFunctions.Funciones;

/// <summary>
/// GET /api/salud → 200 "ok". Para el "Health check" de App Service o un monitor externo.
/// Es anónima a propósito y no devuelve ningún dato interno.
/// <para>
/// Las funciones HTTP tienen un límite de 230 segundos por respuesta (lo impone el balanceador de Azure):
/// para trabajos largos, la función HTTP solo debe encolar un mensaje y responder 202.
/// </para>
/// </summary>
public static class Salud
{
    [Function(nameof(Salud))]
    public static IActionResult Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "salud")] HttpRequest request)
        => new OkObjectResult("ok");
}
