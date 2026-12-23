using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Plantilla.AzureFunctions.Configuracion;
using Plantilla.AzureFunctions.Procesos;

var builder = FunctionsApplication.CreateBuilder(args);

// Integración con ASP.NET Core para las funciones HTTP (HttpRequest / IActionResult).
builder.ConfigureFunctionsWebApplication();

// Application Insights desde el worker. La cadena de conexión sale de APPLICATIONINSIGHTS_CONNECTION_STRING.
builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// Por defecto Application Insights solo guarda Warning o superior de los logs del worker.
// Se quita esa regla para que mande lo que diga "logging" en host.json.
builder.Logging.Services.Configure<LoggerFilterOptions>(options =>
{
    var reglaPorDefecto = options.Rules.FirstOrDefault(rule =>
        rule.ProviderName == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider");
    if (reglaPorDefecto is not null)
    {
        options.Rules.Remove(reglaPorDefecto);
    }
});

// Credenciales centralizadas (tabla SQL) + fábrica de ServiceClient por cliente.
builder.Services.AddCredencialesDataverse();

// Procesos de negocio. Cada proceso nuevo se registra acá y se elige por nombre.
builder.Services.AddProcesos(procesos =>
{
    procesos.Agregar<ProcesoEjemplo>();
    procesos.Agregar<TareaProgramadaEjemplo>();
});

builder.Build().Run();
