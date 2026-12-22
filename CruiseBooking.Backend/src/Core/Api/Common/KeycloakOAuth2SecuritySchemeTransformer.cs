using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Core.Api.Common;

/// <summary>Adds the Keycloak OAuth2 authorization code security scheme to the generated OpenAPI document so Scalar can sign in against Keycloak.</summary>
/// <param name="configuration">Provides the Keycloak authority used to build the OAuth2 endpoints.</param>
internal sealed class KeycloakOAuth2SecuritySchemeTransformer(IConfiguration configuration) : IOpenApiDocumentTransformer
{
    const string SchemeName = "OAuth2";

    readonly IConfiguration _configuration = configuration;

    /// <summary>Registers the OAuth2 security scheme on the document and requires it on every operation.</summary>
    /// <param name="document">The OpenAPI document being generated.</param>
    /// <param name="context">Contextual information about the document being transformed.</param>
    /// <param name="cancellationToken">A token to observe for cancellation.</param>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var authority = _configuration["Keycloak:Authority"];

        if (string.IsNullOrWhiteSpace(authority))
        {
            return Task.CompletedTask;
        }

        var baseUrl = authority.TrimEnd('/');

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            [SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri($"{baseUrl}/protocol/openid-connect/auth"),
                        TokenUrl = new Uri($"{baseUrl}/protocol/openid-connect/token"),
                        Scopes = new Dictionary<string, string>
                        {
                            ["openid"] = "OpenID Connect",
                            ["profile"] = "User profile"
                        }
                    }
                }
            }
        };

        foreach (var operation in document.Paths.Values.SelectMany(path => path.Operations!))
        {
            operation.Value.Security ??= [];
            operation.Value.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SchemeName, document)] = []
            });
        }

        return Task.CompletedTask;
    }
}
