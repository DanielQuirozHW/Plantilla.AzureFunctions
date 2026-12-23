using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Plantilla.AzureFunctions.Configuracion;

namespace Plantilla.AzureFunctions.Credenciales;

/// <summary>
/// Lee la tabla compartida de credenciales (mismo modelo que API.Web.US21 / HWAPortales):
/// columnas <c>Cliente, Url, ClientId, ClientSecret, AzureAdTenantId</c>.
/// </summary>
internal sealed class SqlCredencialStore : ICredencialStore
{
    private readonly string _connectionString;
    private readonly string _consulta;
    private readonly ILogger<SqlCredencialStore> _logger;

    public SqlCredencialStore(IOptions<CredencialesOptions> options, ILogger<SqlCredencialStore> logger)
    {
        _connectionString = options.Value.ConnectionString;
        _consulta = ConstruirConsulta(options.Value.Tabla);
        _logger = logger;
    }

    public async Task<CredencialDataverse?> ObtenerAsync(string cliente, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cliente);

        await using var conexion = new SqlConnection(_connectionString);
        await conexion.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var comando = new SqlCommand(_consulta, conexion);
        comando.Parameters.Add(new SqlParameter("@cliente", System.Data.SqlDbType.NVarChar, 200) { Value = cliente });

        await using var lector = await comando.ExecuteReaderAsync(System.Data.CommandBehavior.SingleRow, cancellationToken)
            .ConfigureAwait(false);

        if (!await lector.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            _logger.LogWarning("No hay credencial para el cliente {Cliente}", cliente);
            return null;
        }

        var url = lector.GetString(0);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException($"La URL de Dataverse del cliente '{cliente}' no es una URL https válida.");
        }

        return new CredencialDataverse(
            Cliente: cliente,
            Url: uri,
            ClientId: lector.GetString(1),
            TenantId: lector.GetString(3),
            ClientSecretCifrado: lector.GetString(2));
    }

    /// <summary>
    /// Arma la consulta. El nombre de la tabla ya viene validado por <see cref="CredencialesOptions"/>,
    /// y además se pone cada parte entre corchetes. El cliente va SIEMPRE como parámetro.
    /// </summary>
    internal static string ConstruirConsulta(string tabla)
    {
        var partes = tabla.Split('.');
        if (partes.Length is < 1 or > 2 || partes.Any(p => p.Length == 0 || !p.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')))
        {
            throw new ArgumentException("Nombre de tabla inválido.", nameof(tabla));
        }

        var nombre = string.Join('.', partes.Select(p => $"[{p}]"));
        return $"SELECT TOP (1) [Url], [ClientId], [ClientSecret], [AzureAdTenantId] FROM {nombre} WHERE [Cliente] = @cliente";
    }
}
