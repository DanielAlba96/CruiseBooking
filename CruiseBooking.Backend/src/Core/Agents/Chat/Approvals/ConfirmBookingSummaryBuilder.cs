using Core.Agents.Common;
using Core.Agents.Models;
using Core.Application.Common.Exceptions;
using Shared.Domain.Repositories;
using Shared.Domain.Services;

namespace Core.Agents.Chat.Approvals;

internal class ConfirmBookingSummaryBuilder(ICacheService cacheService, IExtraRepository extraRepository) : IApprovalSummaryBuilder
{
    private readonly ICacheService _cacheService = cacheService;
    private readonly IExtraRepository _extraRepository = extraRepository;

    public async Task<ApprovalSummary> GetSummaryAsync(Guid sessionId, IDictionary<string, object?>? arguments,
        CancellationToken cancellationToken = default)
    {
        var draft = await _cacheService.GetAsync<BookingDraft>(ChatCacheKeyReference.Draft(sessionId), cancellationToken);
        if (draft is null || draft.Cabins.Count == 0)
        {
            throw new ValidationException("No hay camarotes en la reserva");
        }

        var availableExtras = await _extraRepository.GetExtrasAsync(draft.CruiseDateId);
        var extraPrices = availableExtras.ToDictionary(e => e.ExtraId, e => e.Price);

        List<SummaryCabinLine> cabins = [];
        List<SummaryExtraLine> extras = [];

        decimal total = 0.0m;

        foreach (var cabin in draft.Cabins)
        {
            total += cabin.Price;
            cabins.Add(new SummaryCabinLine(cabin.Name, cabin.Occupants, cabin.Price));
        }

        foreach (var extra in draft.Extras)
        {
            var price = extraPrices[extra.ExtraId];
            total += price;
            extras.Add(new SummaryExtraLine(extra.Name, price));
        }

        return new BookingConfirmationSummary(
            "Resumen de su reserva",
            draft.CruiseName,
            draft.ShipName,
            draft.DepartureDate,
            cabins,
            extras,
            total);
    }
}
