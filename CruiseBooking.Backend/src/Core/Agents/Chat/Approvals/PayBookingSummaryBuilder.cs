using Core.Agents.Models;
using Core.Application.Common.CQRS;
using Core.Application.Common.Exceptions;
using Core.Application.UseCases.Bookings;
using Core.Application.UseCases.Payments;

namespace Core.Agents.Chat.Approvals;

internal class PayBookingSummaryBuilder(IMediator mediator) : IApprovalSummaryBuilder
{
    private readonly IMediator _mediator = mediator;

    public async Task<ApprovalSummary> GetSummaryAsync(Guid sessionId, IDictionary<string, object?>? arguments,
        CancellationToken cancellationToken = default)
    {
        if (arguments is null
            || !arguments.TryGetValue("bookingId", out var value)
            || !int.TryParse(value?.ToString(), out var bookingId))
        {
            throw new ValidationException("No se ha especificado un id de reserva válido");
        }

        if (!arguments.TryGetValue("paymentMethodId", out var method)
            || method?.ToString() is not { Length: > 0 } paymentMethodId)
        {
            throw new ValidationException("No se ha especificado un método de pago");
        }

        var paymentMethods = await _mediator.Send(new GetPaymentMethods(), cancellationToken);
        var paymentMethod = paymentMethods.FirstOrDefault(p => p.Id == paymentMethodId)
            ?? throw new ValidationException("El método de pago no está dado de alta en la cuenta del usuario.");

        var booking = await _mediator.Send(new GetBookingDetail(bookingId), cancellationToken);

        var card = new SummaryPaymentMethod(
            paymentMethod.Card.Brand,
            paymentMethod.Card.Last4,
            (int)paymentMethod.Card.ExpMonth,
            (int)paymentMethod.Card.ExpYear);

        var subtotal = booking.Cabins.Sum(c => c.Price) + booking.Extras.Sum(e => e.Price);
        var taxed = await _mediator.Send(new GetTaxRate(subtotal), cancellationToken);

        return new PaymentSummary(
            "Resumen del cobro",
            new(booking.Id, booking.Name, booking.Destination, booking.ShipName, booking.StartDate, booking.EndDate),
            [.. booking.Cabins.Select(c => new SummaryCabinLine(c.TypeName, c.Occupants, c.Price))],
            [.. booking.Extras.Select(e => new SummaryExtraLine(e.Name, e.Price))],
            card,
            subtotal,
            taxed.TaxPercentage,
            taxed.TotalAmount);
    }
}
