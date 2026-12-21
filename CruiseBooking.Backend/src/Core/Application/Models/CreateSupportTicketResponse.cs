namespace Core.Application.Models;

/// <summary>Respuesta al crear un ticket de soporte.</summary>
/// <param name="TicketId">Identificador del ticket de soporte creado.</param>
public sealed record CreateSupportTicketResponse(int TicketId);