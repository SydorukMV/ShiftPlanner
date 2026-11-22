using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ShiftPlanner.Api.OpenApi;

public sealed class KeycloakDocumentTransformer(IConfiguration configuration) : IOpenApiDocumentTransformer
{
    public const string SchemeName = "OAuth2";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        var authority = configuration["Oidc:Authority"]!;
        document.Info = new OpenApiInfo
        {
            Title = "Shift Planner API",
            Version = "v1",
            Description = "Web API системи планування робочих змін (варіант 31)",
            Contact = new OpenApiContact { Name = "Кафедра ПЗ", Url = new Uri("https://pz.lpnu.ua") },
            License = new OpenApiLicense { Name = "MIT" }
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Description = "OpenID Connect (Keycloak), Authorization Code + PKCE",
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri($"{authority}/protocol/openid-connect/auth"),
                    TokenUrl = new Uri($"{authority}/protocol/openid-connect/token"),
                    Scopes = new Dictionary<string, string>
                    {
                        ["openid"] = "Ідентифікація користувача",
                        ["profile"] = "Профіль",
                        ["email"] = "Email"
                    }
                }
            }
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = ["openid", "profile", "email"]
        });
        return Task.CompletedTask;
    }
}
