namespace Core.Agents.Settings;

/// <summary>
/// Opciones de configuración del proveedor de IA local (Ollama).
/// </summary>
public sealed class LocalProviderSettings
{
    /// <summary>
    /// Obtiene o establece la URL base del servidor de IA local.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el nombre del modelo de IA a utilizar.
    /// </summary>
    public string Model { get; set; } = string.Empty;
}