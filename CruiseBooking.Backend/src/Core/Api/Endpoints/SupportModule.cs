using Carter;
using Core.Application.Common.CQRS;
using Core.Application.Models;
using Core.Application.UseCases.Support;

namespace Core.Api.Endpoints;

public sealed class SupportModule : ICarterModule
{
    /// <summary>Registra los endpoints de soporte en el constructor de rutas.</summary>
    /// <param name="app">Generador de rutas de endpoints.</param>
    /// <remarks>
    /// Configura un endpoint bajo el grupo <c>/api/support</c>:
    /// <list type="bullet">
    /// <item><description>POST <c></c> — Crear un nuevo ticket de soporte.</description></item>
    /// </list>
    /// Todos los endpoints requieren autorización válida.
    /// </remarks>
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var supportGroup = app.MapGroup("/api/support").RequireAuthorization();

        supportGroup.MapPost("", async (
            CreateSupportTicketRequest request,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var ticket = await mediator.Send(new CreateSupportTicket(request), cancellationToken);
            return Results.Created((string?)null,  ticket);
        });
    }
}
