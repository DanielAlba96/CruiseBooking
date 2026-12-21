using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Core.Application.Abstractions;

public interface ITicketCategoryClassifier
{
    Task<TicketCategory> ClassifyAsync(string title, string description);
}
