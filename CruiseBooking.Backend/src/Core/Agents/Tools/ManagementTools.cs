using Core.Agents.Common;
using Core.Application.Common.CQRS;
using Core.Application.Models;
using Core.Application.UseCases.Bookings;
using Core.Application.UseCases.Payments;
using Shared.Domain.Entities;
using Shared.Domain.Exceptions;
using Shared.Domain.Models;
using System.ComponentModel;
using System.Text.Json;

namespace Core.Agents.Tools;

/// <summary>
/// Herramientas de gestion de reservas existentes expuestas al modelo de lenguaje.
/// </summary>
internal sealed class ManagementTools(IMediator mediator)
{
    private readonly IMediator _mediator = mediator;

    [DisplayName(ManagementToolNames.GetMyBookings)]
    [Description("Devuelve todas las reservas del usuario")]
    public async Task<string> GetMyBookings()
    {
        IReadOnlyList<GetCurrentUserBookingSummaryDtoResponse> bookings;
        try
        {
            bookings = await _mediator.Send(new GetBookingsSummary());
        }
        catch (ControlledException ex)
        {
            return JsonSerializer.Serialize(new { ok = true, error = ex.Message });
        }

        var result = bookings.Select(b => new
        {
            booking_id = b.Id,
            cruise_name = b.Name,
            destination = b.Destination,
            start_date = b.StartDate.ToString("yyyy-MM-dd"),
            end_date = b.EndDate.ToString("yyyy-MM-dd"),
            passenger_count = b.PassengerCount,
            status = Enum.GetName(b.Status),
            can_pay = b.Status is BookingStatus.Created or BookingStatus.PendingPayment,
            can_cancel = b.Status != BookingStatus.Canceled
        });

        return JsonSerializer.Serialize(new { ok = true, bookings = result });
    }

    [DisplayName(ManagementToolNames.GetBookingDetail)]
    [Description("Devuelve el desglose de camarotes, extras y precios para una reserva existente")]
    public async Task<string> GetBookingDetail(
        [Description("Id de la reserva")] int bookingId)
    {
        GetCurrentUserBookingDetailDtoResponse booking;
        decimal subtotal;
        decimal total;
        try
        {
            booking = await _mediator.Send(new GetBookingDetail(bookingId));
            subtotal = booking.Cabins.Sum(c => c.Price) + booking.Extras.Sum(e => e.Price);

            // Lo ya cobrado manda; si no hay cargo, se calcula el impuesto que se aplicaría ahora.
            total = booking.ChargedAt.HasValue
                ? booking.ChargeAmount
                : (await _mediator.Send(new GetTaxRate(subtotal))).TotalAmount;
        }
        catch (ControlledException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message });
        }

        return JsonSerializer.Serialize(new
        {
            ok = true,
            booking_id = booking.Id,
            cabins = booking.Cabins.Select(c => new
            {
                name = c.TypeName,
                occupants = c.Occupants,
                price = c.Price
            }),
            extras = booking.Extras.Select(e => new
            {
                name = e.Name,
                price = e.Price
            }),
            subtotal_without_taxes = subtotal,
            total_with_taxes = total
        });
    }

    [DisplayName(ManagementToolNames.GetPaymentMethods)]
    [Description("Devuelve los medios de pago que el usuario tiene dados de alta en su cuenta")]
    public async Task<string> GetPaymentMethods()
    {
        List<PaymentMethodResponse> paymentMethods;
        try
        {
            paymentMethods = await _mediator.Send(new GetPaymentMethods());
        }
        catch (ControlledException ex)
        {
            return JsonSerializer.Serialize(new { ok = false, error = ex.Message });
        }

        if (paymentMethods.Count == 0)
        {
            return JsonSerializer.Serialize(new
            {
                ok = true,
                payment_methods = Array.Empty<object>(),
                message = "El usuario no tiene ninguna tarjeta dada de alta. Debe añadirla desde su perfil en la web: no puedes hacerlo tú ni pedirle los datos."
            });
        }

        var result = paymentMethods.Select(p => new
        {
            payment_method_id = p.Id,
            brand = p.Card.Brand,
            last4 = p.Card.Last4,
            expires = $"{p.Card.ExpMonth:00}/{p.Card.ExpYear}"
        });

        return JsonSerializer.Serialize(new { ok = true, payment_methods = result });
    }

    [DisplayName(ManagementToolNames.PayBooking)]
    [Description("Paga una reserva existente")]
    public async Task<string> PayBooking(
        [Description("Id de la reserva")] int bookingId,
        [Description("Identificador del método de pago elegido")] string paymentMethodId)
    {
        try
        {
            var paymentMethods = await _mediator.Send(new GetPaymentMethods());
            var paymentMethod = paymentMethods.FirstOrDefault(p => p.Id == paymentMethodId);
            if (paymentMethod is null)
            {
                return JsonSerializer.Serialize(new { ok = false, error = "Ese método de pago no está dado de alta en la cuenta del usuario. Usa únicamente uno de los que devuelve get_payment_methods." });
            }

            await _mediator.Send(new PayBooking(bookingId, new PayBookingRequest(paymentMethodId)));
        }
        catch (ControlledException ex)
        {
            return JsonSerializer.Serialize(new { ok = false, error = ex.Message });
        }

        return JsonSerializer.Serialize(new
        {
            ok = true,
            bookingId,
            message = "Se ha pagado correctamente la reserva."
        });
    }

    [DisplayName(ManagementToolNames.CancelBooking)]
    [Description("Cancela una reserva existente")]
    public async Task<string> CancelBooking(
        [Description("Id de la reserva")] int bookingId)
    {
        try
        {
            await _mediator.Send(new CancelBooking(bookingId));
        }
        catch (ControlledException ex)
        {
            return JsonSerializer.Serialize(new { ok = false, error = ex.Message });
        }

        return JsonSerializer.Serialize(new
        {
            ok = true,
            bookingId,
            message = "Se ha cancelado correctamente la reserva."
        });
    }
}
