using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace desafioMyde.Common.OpenApi;

/// <summary>
/// Configures the OpenAPI document with metadata, Bearer JWT security scheme,
/// and per-operation security requirements derived from [Authorize] attributes.
/// </summary>
internal static class OpenApiExtensions
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddCustomOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(opts =>
        {
            // ── Document-level: metadata + security scheme + global security ────
            opts.AddDocumentTransformer((doc, _, _) =>
            {
                doc.Info = new OpenApiInfo
                {
                    Title   = "desafioMyde — Credit Proposals API",
                    Version = "v1",
                    Description = """
                        Multi-tenant REST API for managing credit proposals in the financial sector.

                        ## Authentication
                        All protected routes require a **Bearer JWT** obtained from `POST /api/auth/login`.
                        Click **Authorize** (🔒) and paste your token.

                        ## Multi-tenancy
                        Data is fully isolated per tenant. The user's `tenant_id` is embedded in the JWT
                        and applied automatically — no tenant header needed.

                        ## Rate limits
                        | Route group | Limit |
                        |---|---|
                        | `POST /api/auth/login` | 10 req / 60 s per IP |
                        | Authenticated API routes | 100 req / 60 s per user |
                        | `POST /api/webhooks/bank-callback` | 120 req / 60 s per IP |

                        ## Async flows
                        `POST /api/proposals/simulate` and `POST /api/proposals/{id}/submit` return
                        **202 Accepted** immediately. The SQS worker calls the Mock Bank; the result
                        is delivered back via `POST /api/webhooks/bank-callback`.
                        """
                };

                // Register the Bearer security scheme in components
                doc.Components ??= new OpenApiComponents();
                var bearerSchemeDefinition = new OpenApiSecurityScheme
                {
                    Type         = SecuritySchemeType.Http,
                    Scheme       = "bearer",
                    BearerFormat = "JWT",
                    Description  = "Paste the JWT access token returned by the login endpoint."
                };
                doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                doc.Components.SecuritySchemes[BearerScheme] = bearerSchemeDefinition;

                // Set as global default: all operations require Bearer unless they opt-out
                doc.Security ??= new List<OpenApiSecurityRequirement>();
                doc.Security.Add(new OpenApiSecurityRequirement
                {
                    { new OpenApiSecuritySchemeReference(BearerScheme), new List<string>() }
                });

                return Task.CompletedTask;
            });

            // ── Per-operation: public endpoints explicitly opt out of global security ──
            opts.AddOperationTransformer((operation, context, _) =>
            {
                var isAnonymous = !context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<AuthorizeAttribute>()
                    .Any();

                if (isAnonymous)
                {
                    // Override global security with empty → no auth required
                    operation.Security = [];
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }
}

