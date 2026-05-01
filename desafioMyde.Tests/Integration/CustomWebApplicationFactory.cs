using Amazon.SQS;
using desafioMyde.Infrastructure.Data;
using desafioMyde.Infrastructure.ExternalServices;
using desafioMyde.Infrastructure.Messaging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;

namespace desafioMyde.Tests.Integration;

/// <summary>
/// Custom WebApplicationFactory that replaces external dependencies with fakes
/// so integration tests run without Docker (no PostgreSQL, SQS, or Mock Bank needed).
/// Each factory instance gets its own isolated InMemory database.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    /// <summary>Captures proposal IDs enqueued during tests (for assertions).</summary>
    public FakeSqsService FakeSqs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");

        builder.ConfigureServices(services =>
        {
            // ── Replace PostgreSQL with InMemory ──────────────────────────────
            // Must remove BOTH DbContextOptions<T> AND IDbContextOptionsConfiguration<T>
            // otherwise EF Core sees two providers (Npgsql + InMemory) and throws.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<AppDbContext>));

            services.AddDbContext<AppDbContext>(opts =>
                opts.UseInMemoryDatabase(_dbName));

            // ── Replace real IAmazonSQS (no LocalStack needed) ───────────────
            services.RemoveAll<IAmazonSQS>();
            services.AddSingleton<IAmazonSQS>(_ => new Mock<IAmazonSQS>().Object);

            // ── Replace ISqsService with a capture-capable fake ───────────────
            services.RemoveAll<ISqsService>();
            services.AddSingleton<ISqsService>(FakeSqs);

            // ── Remove ProposalWorker (no SQS polling in tests) ───────────────
            var workerDescriptor = services.FirstOrDefault(d =>
                d.ServiceType == typeof(IHostedService) &&
                d.ImplementationType == typeof(ProposalWorker));
            if (workerDescriptor is not null) services.Remove(workerDescriptor);

            // ── Replace IMockBankClient with a no-op fake ─────────────────────
            services.RemoveAll<IMockBankClient>();
            services.AddScoped<IMockBankClient, FakeMockBankClient>();
        });
    }
}



