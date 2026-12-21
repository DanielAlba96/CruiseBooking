namespace Core.Agents.Settings;

public sealed class OpenAIProviderSettings
{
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
