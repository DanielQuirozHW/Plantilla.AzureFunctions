using Microsoft.Extensions.DependencyInjection;

namespace Plantilla.AzureFunctions.Procesos;

/// <summary>Registro de procesos desde Program.cs: <c>procesos.Agregar&lt;MiProceso&gt;()</c>.</summary>
public sealed class RegistroProcesos(IServiceCollection services)
{
    public RegistroProcesos Agregar<TProceso>() where TProceso : class, IProceso
    {
        services.AddSingleton<IProceso, TProceso>();
        return this;
    }
}
