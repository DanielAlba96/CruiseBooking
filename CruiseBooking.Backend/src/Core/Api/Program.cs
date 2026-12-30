using AgentMemory.Neo4j.Infrastructure;
using Carter;
using Core.Agents;
using Core.Api.Common;
using Core.Application;
using Core.Infrastructure;
using Scalar.AspNetCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddKeycloakAuthentication(
    builder.Configuration["Keycloak:Authority"],
    builder.Configuration["Keycloak:Audience"],
    builder.Environment.IsProduction());

builder.AddCoreInfrastructureServices();
builder.Services.AddCoreApplicationServices();
builder.AddCoreAgentServices();

builder.Services.AddAGUIServer();

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<KeycloakOAuth2SecuritySchemeTransformer>());

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddAuthorization();
builder.Services.AddCarter();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance =
            $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

        context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);
    };
});

builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource("CruiseAssistant"));

builder.Logging.AddConsole();

var app = builder.Build();

// Configuracion inicial de Neo4j
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider
        .GetRequiredService<ISchemaBootstrapper>()
        .BootstrapAsync();
}

app.ApplyMigrations();

app.MapDefaultEndpoints();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options
            .WithTitle("CruiseBooking API")
            .AddPreferredSecuritySchemes("OAuth2")
            .AddAuthorizationCodeFlow("OAuth2", flow =>
            {
                flow.ClientId = builder.Configuration["Keycloak:ClientId"];
                flow.RedirectUri = builder.Configuration["Keycloak:RedirectUri"];
                flow.Pkce = Pkce.Sha256;
                flow.CredentialsLocation = CredentialsLocation.Body;
                flow.SelectedScopes = ["openid", "profile"];
                flow.ClientSecret = builder.Configuration["Keycloak:ClientSecret"];
            });
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.UseUserInfoValidation();

app.MapCarter();

await app.RunAsync();
