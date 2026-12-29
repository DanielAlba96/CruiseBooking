using Microsoft.AspNetCore.Components;

namespace CruiseBooking.Components.Shared.Approvals;

/// <summary>
/// Desglose de subtotal, impuestos y total de los resumenes de aprobacion.
/// </summary>
public partial class SummaryTotalsView
{
    /// <summary>
    /// Obtiene o establece el importe sin impuestos.
    /// </summary>
    [Parameter]
    public decimal Subtotal { get; set; }

    /// <summary>
    /// Obtiene o establece el porcentaje de impuesto aplicado.
    /// </summary>
    [Parameter]
    public string TaxPercentage { get; set; } = string.Empty;

    /// <summary>
    /// Obtiene o establece el importe con impuestos.
    /// </summary>
    [Parameter]
    public decimal Total { get; set; }

    /// <summary>
    /// Obtiene o establece el texto que acompana al importe total.
    /// </summary>
    [Parameter]
    public string TotalLabel { get; set; } = "Total";
}
