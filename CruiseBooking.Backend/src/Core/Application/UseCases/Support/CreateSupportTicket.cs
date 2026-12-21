using Core.Application.Abstractions;
using Core.Application.Common.CQRS;
using Core.Application.Common.Exceptions;
using Core.Application.Models;
using Core.Application.Resources;
using Shared.Domain.Entities;
using Shared.Domain.Repositories;

namespace Core.Application.UseCases.Support;

/// <summary>Crea un ticket de soporte para el usuario autenticado.</summary>
/// <param name="Request">Título y descripción del ticket a crear.</param>
public sealed record CreateSupportTicket(CreateSupportTicketRequest Request) : IRequest<CreateSupportTicketResponse>;

/// <summary>Atiende <see cref="CreateSupportTicket"/>.</summary>
/// <param name="supportTicketRepository">Repositorio de tickets de soporte.</param>
/// <param name="userInfo">Datos del usuario autenticado en la petición actual.</param>
public sealed class CreateSupportTicketHandler(
    ISupportTicketRepository supportTicketRepository,
    ITicketCategoryClassifier ticketCategoryClassifier,
    UserInfo userInfo) : IRequestHandler<CreateSupportTicket, CreateSupportTicketResponse>
{
    private readonly ISupportTicketRepository _supportTicketRepository = supportTicketRepository;
    private readonly UserInfo _userInfo = userInfo;

    /// <inheritdoc />
    public async Task<CreateSupportTicketResponse> Handle(CreateSupportTicket request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Request.Title))
        {
            throw new ValidationException(ErrorMessages.SupportTicketTitleRequired);
        }

        if (string.IsNullOrWhiteSpace(request.Request.Description))
        {
            throw new ValidationException(ErrorMessages.SupportTicketDescriptionRequired);
        }

        var title = request.Request.Title.Trim();
        var description = request.Request.Description.Trim();
        var category = await ticketCategoryClassifier.ClassifyAsync(title, description);
        var ticket = await _supportTicketRepository.CreateSupportTicket(new SupportTicket
        {
            UserId = _userInfo.Id,
            Title = title,
            Description = description,
            Category = category
        });

        return new CreateSupportTicketResponse(ticket.Id);
    }
}
