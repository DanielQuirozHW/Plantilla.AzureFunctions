using Microsoft.Extensions.DependencyInjection;
using Plantilla.AzureFunctions.Credenciales;
using Plantilla.AzureFunctions.Dataverse;
using Plantilla.AzureFunctions.Procesos;

namespace Plantilla.AzureFunctions.Configuracion;

internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra la resolución de credenciales y la fábrica de clientes de Dataverse.
    /// Para cambiar DÓNDE están los secretos (por ejemplo, Key Vault), se reemplaza
    /// <see cref="ISecretProtector"/> o <see cref="ICredencialStore"/>: el resto no cambia.
    /// </summary>
    public static IServiceCollection AddCredencialesDataverse(this IServiceCollection services)
    {
        services.AddOptions<CredencialesOptions>()
            .BindConfiguration(CredencialesOptions.Seccion)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMemoryCache();

        services.AddSingleton<ISecretProtector, LegacyAesSecretProtector>();
        services.AddSingleton<SqlCredencialStore>();
        services.AddSingleton<ICredencialStore>(sp =>
            ActivatorUtilities.CreateInstance<CachedCredencialStore>(sp, sp.GetRequiredService<SqlCredencialStore>()));

        services.AddSingleton<IDataverseClientFactory, DataverseClientFactory>();
        return services;
    }

    public static IServiceCollection AddProcesos(this IServiceCollection services, Action<RegistroProcesos> configurar)
    {
        var registro = new RegistroProcesos(services);
        configurar(registro);
        services.AddSingleton<DespachadorProcesos>();
        return services;
    }
}
