using Core.Agents.Chat;
using Core.Agents.Chat.Approvals;
using Core.Agents.Chat.Compaction;
using Core.Agents.Chat.Orchestration;
using Core.Agents.Common;
using Core.Agents.Common.Middleware;
using Core.Agents.Settings;
using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenAI;
using System.ClientModel;

namespace Core.Agents;

/// <summary>
/// Registra los servicios propios de los agentes IA en el contenedor de inyección de dependencias
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de la capa de los agentes IA .
    /// </summary>
    /// <param name="builder">El builder de la aplicación host.</param>
    /// <returns>El mismo builder, para poder encadenar llamadas.</returns>
    public static IHostApplicationBuilder AddCoreAgentServices(this IHostApplicationBuilder builder)
    {
        var agentsSettings = builder.Configuration.GetSection(AIProvidersSettings.SectionName).Get<AIProvidersSettings>()
            ?? new AIProvidersSettings();

        IChatClient chatClient;
        if (agentsSettings.External.Enabled)
        {
            chatClient = new OpenAIClient(
                    new ApiKeyCredential(agentsSettings.External.ApiKey),
                    new OpenAIClientOptions { Endpoint = new Uri(agentsSettings.External.BaseUrl) })
                .GetChatClient(agentsSettings.External.Model).AsIChatClient();
        }
        else
        {
            chatClient = new OpenAIClient(
                    new ApiKeyCredential(string.Empty),
                    new OpenAIClientOptions { Endpoint = new Uri(agentsSettings.Local.BaseUrl) })
                .GetChatClient(agentsSettings.Local.Model).AsIChatClient();
        }

        builder.Services.AddSingleton<IChatClient>(chatClient);

        builder.Services.AddSingleton<FunctionLoggingMiddleware>();
        builder.Services.AddScoped<IAgentFactory, AgentFactory>();
        builder.Services.AddScoped<IWorkflowFactory, WorkflowFactory>();
        builder.Services.AddScoped<IChatManager, WorkflowChatManager>();

        builder.Services.AddKeyedScoped<IToolApprovalHandler, ConfirmBookingApprovalHandler>(BookingToolNames.ConfirmBooking);
        builder.Services.AddKeyedScoped<IToolApprovalHandler, PayBookingApprovalHandler>(PostSalesToolNames.PayBooking);
        builder.Services.AddKeyedScoped<IToolApprovalHandler, CancelBookingApprovalHandler>(PostSalesToolNames.CancelBooking);

#pragma warning disable MAAI001 // El framework de compaction esta actualmente en fase experimental
        builder.Services.AddSingleton<IChatReducer>(_ => new PipelineCompactionStrategy(
            new BookingContextCompactionStrategy(),
            new TruncationCompactionStrategy(CompactionTriggers.TokensExceed(8_000), 16, CompactionTriggers.TokensExceed(2_000))
        ).AsChatReducer());
#pragma warning restore MAAI001 // El framework de compaction esta actualmente en fase experimental

        return builder;
    }
}
