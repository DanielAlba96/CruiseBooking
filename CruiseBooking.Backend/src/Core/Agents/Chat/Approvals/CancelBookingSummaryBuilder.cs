using Core.Agents.Models;
using Core.Application.Common.CQRS;
using Core.Application.Common.Exceptions;
using Core.Application.UseCases.Bookings;

namespace Core.Agents.Chat.Approvals;

internal class CancelBookingSummaryBuilder(IMediator mediator) : IApprovalSummaryBuilder
{
    private readonly IMediator _mediator = mediator;

    public async Task<ApprovalSummary> GetSummaryAsync(Guid sessionId, IDictionary<string, object?>? arguments,
        CancellationToken cancellationToken = default)
    {
        if (arguments is null
            || !arguments.TryGetValue("bookingId", out var value)
            || !int.TryParse(value?.ToString(), out var bookingId))
        {
            throw new ValidationException("Falta el id de la reserva o no es válido");
        }

        var booking = await _mediator.Send(new GetBookingDetail(bookingId), cancellationToken);

        var alreadyCharged = booking!.ChargedAt.HasValue;

        return new CancellationSummary(
            "Resumen de la cancelación",
             new(booking.Id, booking.Name, booking.Destination, booking.ShipName, booking.StartDate, booking.EndDate),
             [.. booking.Cabins.Select(c => new SummaryCabinLine(c.TypeName, c.Occupants, c.Price))],
             [.. booking.Extras.Select(e => new SummaryExtraLine(e.Name, e.Price))],
             alreadyCharged,
             alreadyCharged ? booking.Cabins.Sum(c => c.Price) + booking.Extras.Sum(e => e.Price) : 0m);
    }
}
