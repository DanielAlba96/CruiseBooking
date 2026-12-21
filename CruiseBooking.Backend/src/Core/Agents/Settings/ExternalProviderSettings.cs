namespace Core.Agents.Settings;

/// <summary>
/// Opciones de configuración del proveedor de IA externo (compatible con OpenAI).
/// </summary>
public sealed class ExternalProviderSettings
{
    /// <summary>
    /// Obtiene o establece un valor que indica si se debe usar el proveedor externo en lugar del local.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Obtiene o establece la URL base del servidor.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el nombre del modelo de IA a utilizar.
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece la clave privada para acceder a la API.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
