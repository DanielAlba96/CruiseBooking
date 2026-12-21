namespace Core.Application.Models;

/// <summary>Datos del ticket de soporte a crear por el usuario autenticado.</summary>
/// <param name="Title">Título corto que resume el problema o consulta.</param>
/// <param name="Description">Descripción detallada del problema o consulta.</param>
public sealed record CreateSupportTicketRequest(string Title, string Description);