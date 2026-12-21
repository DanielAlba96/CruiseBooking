namespace Core.Agents.Settings;

/// <summary>
/// Opciones de configuración de los proveedores de IA para los agentes.
/// </summary>
public sealed class AIProvidersSettings
{
    public const string SectionName = "AIProviders";

    /// <summary>
    /// Obtiene o establece la configuración del proveedor de IA local, usado por defecto.
    /// </summary>
    public LocalProviderSettings Local { get; set; } = new();

    /// <summary>
    /// Obtiene o establece la configuración del proveedor de IA externo.
    /// </summary>
    public ExternalProviderSettings External { get; set; } = new();
}
