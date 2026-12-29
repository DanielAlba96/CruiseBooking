namespace Core.Agents.Common;

/// <summary>
/// Nombres con los que las herramientas de gestión de reservas se exponen al modelo de lenguaje.
/// Coinciden con el <see cref="System.ComponentModel.DisplayNameAttribute"/> de cada método de
/// <c>ManagementTools</c> y son los que aparecen en <c>FunctionCallContent.Name</c>.
/// <see cref="PayBooking"/> y <see cref="CancelBooking"/> se usan además como discriminador de tipo en la
/// serialización polimórfica de <c>ApprovalSummary</c> y como clave de los <c>IApprovalSummaryBuilder</c>
/// registrados con <c>AddKeyedScoped</c>.
/// </summary>
internal static class ManagementToolNames
{
    /// <summary>
    /// Listado de las reservas del usuario.
    /// </summary>
    public const string GetMyBookings = "get_my_bookings";

    /// <summary>
    /// Detalle de una reserva existente.
    /// </summary>
    public const string GetBookingDetail = "get_booking_detail";

    /// <summary>
    /// Listado de los métodos de pago del usuario.
    /// </summary>
    public const string GetPaymentMethods = "get_payment_methods";

    /// <summary>
    /// Cobro manual de una reserva pendiente de pago. Requiere aprobación explícita del usuario.
    /// </summary>
    public const string PayBooking = "pay_booking";

    /// <summary>
    /// Cancelación de una reserva existente. Requiere aprobación explícita del usuario.
    /// </summary>
    public const string CancelBooking = "cancel_booking";
}
