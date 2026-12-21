using Shared.Domain.Entities;
using Shared.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Shared.Persistence.Repositories;

public class SupportTicketRepository(IDbContextFactory<CruisesDbContext> contextFactory) : ISupportTicketRepository
{
    /// <summary>Crea un nuevo ticket de soporte.</summary>
    public async Task<SupportTicket> CreateSupportTicket(SupportTicket ticket)
    {
        using var context = contextFactory.CreateDbContext();

        context.Add(ticket);
        await context.SaveChangesAsync();

        return ticket;
    }
}