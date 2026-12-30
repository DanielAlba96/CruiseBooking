using Carter;
using Core.Agents.Chat;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;

namespace Core.Api.Endpoints;

/// <summary>Módulo Carter que expone el endpoint de chat interactivo con streaming.</summary>
public sealed class ChatModule : ICarterModule
{
    /// <summary>Agrega las rutas de chat al constructor de endpoints.</summary>
    /// <param name="app">Constructor de rutas de endpoints.</param>
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/chat").RequireAuthorization();

        group.MapAGUIServer("", ctx => ctx.RequestServices.GetRequiredService<CruiseAssistantAgent>()
            .AsBuilder()
            .UseLogging()
            .Build(ctx.RequestServices));
    }
}
