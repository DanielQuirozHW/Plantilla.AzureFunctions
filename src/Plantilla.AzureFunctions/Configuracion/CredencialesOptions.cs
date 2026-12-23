using System.ComponentModel.DataAnnotations;

namespace Plantilla.AzureFunctions.Configuracion;

/// <summary>
/// Configuración de la sección <c>Credenciales</c> (en Azure: app settings <c>Credenciales__...</c>).
/// Se valida al arrancar: si falta algo obligatorio, la Function App no levanta.
/// </summary>
public sealed class CredencialesOptions
{
    public const string Seccion = "Credenciales";

    /// <summary>
    /// Cadena de conexión a la base que tiene la tabla de credenciales.
    /// Recomendado: <c>Authentication=Active Directory Managed Identity</c> en Azure y
    /// <c>Authentication=Active Directory Default</c> en local, así no hay contraseña de SQL en ningún lado.
    /// </summary>
    [Required]
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Tabla con las credenciales, con o sin esquema. Solo letras, números y "_".</summary>
    [Required]
    [RegularExpression(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)?$",
        ErrorMessage = "Credenciales:Tabla solo admite 'tabla' o 'esquema.tabla' con letras, números y '_'.")]
    public string Tabla { get; set; } = "dbo.Credenciales";

    /// <summary>
    /// Segundos que se guarda en memoria la fila (con el secreto todavía cifrado).
    /// Si se rota un client secret, la Function lo toma solo en este tiempo como máximo.
    /// </summary>
    [Range(0, 3600)]
    public int CacheSegundos { get; set; } = 300;

    /// <summary>
    /// Cliente a usar cuando el mensaje no trae uno. Útil cuando la Function App atiende a un solo cliente.
    /// </summary>
    public string? ClientePorDefecto { get; set; }
}
