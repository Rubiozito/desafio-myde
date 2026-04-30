using System.Text;
using Amazon.SQS;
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
}

