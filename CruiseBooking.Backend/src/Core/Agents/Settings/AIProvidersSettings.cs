namespace Core.Agents.Settings;

/// <summary>
/// Opciones de configuración de los proveedores de IA para los agentes.
/// </summary>
public sealed class AIProvidersSettings
{
    public const string SectionName = "AIProviders";

    /// <summary>
    /// Proveedor del modelo usado en los agentes de chat
    /// </summary>
    public OpenAIProviderSettings Chat { get; set; }

    /// <summary>
    /// Proveedor del modelo de decision
    /// </summary>
    public OpenAIProviderSettings Decision { get; set; }
    public OpenAIProviderSettings Embedding { get; set; }
}
