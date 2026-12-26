using AgentMemory;
using AgentMemory.Abstractions.Options;
using AgentMemory.AgentFramework;
using Core.Agents.Chat;
using Core.Agents.Chat.Approvals;
using Core.Agents.Chat.Compaction;
using Core.Agents.Chat.Orchestration;
using Core.Agents.Common;
using Core.Agents.Common.Middleware;
using Core.Agents.Decision;
using Core.Agents.Settings;
using Core.Application.Abstractions;
using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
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
        var aiSettings = builder.Configuration.GetSection(AIProvidersSettings.SectionName).Get<AIProvidersSettings>()
            ?? new AIProvidersSettings();

        // Acepta cualquier endpoint que sea compatible con OpenAI, tanto local como externo
        var chatClient = new OpenAIClient(
            new ApiKeyCredential(aiSettings.Chat.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(aiSettings.Chat.BaseUrl) }
         ).GetChatClient(aiSettings.Chat.Model).AsIChatClient();
        builder.Services.AddSingleton<IChatClient>(chatClient);

        var embeddingClient = new OpenAIClient(
            new ApiKeyCredential(aiSettings.Embedding.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(aiSettings.Embedding.BaseUrl) });
        builder.Services.AddEmbeddingGenerator(
            embeddingClient.GetEmbeddingClient(aiSettings.Embedding.Model).AsIEmbeddingGenerator());

#pragma warning disable MEAI001 // IDecisionClient esta actualmente en fase experimental.
        // Usamos un modelo de decision local con un cliente basado en el protoloco System One proporcionado por Microsoft
        var decisionClient = new LlamaDecisionClient(new Uri(aiSettings.Decision.BaseUrl));
        builder.Services.AddSingleton<IDecisionClient>(decisionClient);
#pragma warning restore MEAI001 // IDecisionClient esta actualmente en fase experimental.

        // Configurar memoria persistente mediante Neo4j
        builder.Services.AddNeo4jAgentMemory(
            configureMemory: o =>
            {
                o.Isolation.Mode = MemoryIsolationMode.StrictMultiTenant;
                o.SharedRecallBudget = 0;
            },
            configureNeo4j: neo4j =>
            {
                neo4j.Uri = builder.Configuration["Neo4j:Uri"]!;
                neo4j.Username = builder.Configuration["Neo4j:Username"]!;
                neo4j.Password = builder.Configuration["Neo4j:Password"]!;
                neo4j.EmbeddingDimensions = 1024;
            },
            configureLlm: _ => { });
        builder.Services.AddAgentMemoryFramework(options =>
        {
            options.AutoExtractOnPersist = true;
            options.ContextFormat.IncludeEntities = true;
            options.ContextFormat.IncludeFacts = true;
            options.ContextFormat.IncludePreferences = true;
            options.RecalledMemoryBeforeQuestion = true;
        });

        builder.Services.AddSingleton<FunctionLoggingMiddleware>();
        builder.Services.AddScoped<IAgentFactory, AgentFactory>();
        builder.Services.AddScoped<IWorkflowFactory, WorkflowFactory>();
        builder.Services.AddScoped<IChatManager, WorkflowChatManager>();
        builder.Services.AddScoped<ITicketCategoryClassifier, TicketCategoryClassifier>();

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
