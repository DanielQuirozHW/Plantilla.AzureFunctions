namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>Lee credenciales por cliente. Las plantillas solo LEEN: nunca escriben en la tabla.</summary>
public interface ICredencialStore
{
    /// <returns>La credencial, o <c>null</c> si el cliente no existe.</returns>
    Task<CredencialDataverse?> ObtenerAsync(string cliente, CancellationToken cancellationToken);
}
