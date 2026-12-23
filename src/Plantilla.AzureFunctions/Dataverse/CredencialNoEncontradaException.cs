namespace Plantilla.AzureFunctions.Dataverse;

public sealed class CredencialNoEncontradaException(string cliente)
    : Exception($"No hay credencial cargada para el cliente '{cliente}'.")
{
    public string Cliente { get; } = cliente;
}
