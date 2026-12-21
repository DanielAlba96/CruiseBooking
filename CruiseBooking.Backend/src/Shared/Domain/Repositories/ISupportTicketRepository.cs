using Shared.Domain.Entities;

namespace Shared.Domain.Repositories;

public interface ISupportTicketRepository
{
    /// <summary>
    /// Crea un nuevo ticket de soporte.
    /// </summary>
    /// <param name="ticket">Ticket de soporte a crear.</param>
    /// <returns>Tarea que devuelve el ticket creado, con su identificador asignado.</returns>
    Task<SupportTicket> CreateSupportTicket(SupportTicket ticket);
}