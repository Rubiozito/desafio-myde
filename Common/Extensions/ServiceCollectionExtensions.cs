using System.Text;
using System.Threading.RateLimiting;
using Amazon.SQS;
using desafioMyde.Common.RateLimiting;
using desafioMyde.Infrastructure.Data;
using desafioMyde.Infrastructure.ExternalServices;
using desafioMyde.Infrastructure.Messaging;
using desafioMyde.Modules.Auth.Services;
using desafioMyde.Modules.Clients.Repositories;
using desafioMyde.Modules.Clients.Services;
using desafioMyde.Modules.Proposals.Repositories;
using desafioMyde.Modules.Proposals.Services;
using desafioMyde.Modules.Webhooks.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace desafioMyde.Common.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseNpgsql(config.GetConnectionString("DefaultConnection")));
        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwtKey = config["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is not configured.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opts =>
            {
                opts.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IProposalRepository, ProposalRepository>();
        services.AddScoped<IProposalService, ProposalService>();
        services.AddScoped<IWebhookService, WebhookService>();
        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IAmazonSQS>(_ =>
        {
            var sqsConfig = new AmazonSQSConfig
            {
                ServiceURL = config["Sqs:ServiceUrl"] ?? "http://localhost:4566"
            };
            return new AmazonSQSClient("test", "test", sqsConfig);
        });
        services.AddSingleton<ISqsService, SqsService>();

        services.AddHttpClient<IMockBankClient, MockBankClient>(client =>
        {
            client.BaseAddress = new Uri(config["MockBank:BaseUrl"] ?? "http://localhost:8001");
        });

        services.AddHostedService<ProposalWorker>();
        return services;
    }

    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(opts =>
        {
            // 429 response body
            opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opts.OnRejected = async (ctx, _) =>
            {
                ctx.HttpContext.Response.ContentType = "application/json";
                await ctx.HttpContext.Response.WriteAsJsonAsync(new
                {
                    title  = "Too Many Requests",
                    status = 429,
                    detail = "Rate limit exceeded. Please slow down and try again later."
                });
            };

            // ── Auth: strict per-IP fixed window (brute-force protection) ─────────
            opts.AddFixedWindowLimiter(RateLimitPolicies.Auth, o =>
            {
                o.Window           = TimeSpan.FromMinutes(1);
                o.PermitLimit      = 10;
                o.QueueLimit       = 0;
                o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            });

            // ── API: sliding window per authenticated user (falls back to IP) ────
            opts.AddPolicy(RateLimitPolicies.Api, httpCtx =>
            {
                // Use the JWT 'sub' claim as partition key when authenticated
                var userId = httpCtx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                          ?? httpCtx.User.FindFirst("sub")?.Value;

                var partitionKey = userId ?? httpCtx.Connection.RemoteIpAddress?.ToString() ?? "anon";

                return RateLimitPartition.GetSlidingWindowLimiter(partitionKey, _ =>
                    new SlidingWindowRateLimiterOptions
                    {
                        Window              = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow   = 6,   // 10-second buckets
                        PermitLimit         = 100,
                        QueueLimit          = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

            // ── Webhook: relaxed per-IP fixed window (bank callback bursts) ──────
            opts.AddFixedWindowLimiter(RateLimitPolicies.Webhook, o =>
            {
                o.Window           = TimeSpan.FromMinutes(1);
                o.PermitLimit      = 120;
                o.QueueLimit       = 0;
                o.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            });
        });

        return services;
    }
}

