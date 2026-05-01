using System.Net.Http.Json;
using System.Text.Json;
using desafioMyde.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace desafioMyde.Tests.Integration;

/// <summary>
/// Base class for integration tests. Provides helpers for auth, JSON parsing,
/// and direct database access for test data setup.
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly HttpClient Client;
    protected readonly CustomWebApplicationFactory Factory;

    // Seeded credentials (from DatabaseSeeder)
    protected const string AlphaEmail    = "admin@alpha.com";
    protected const string BetaEmail     = "admin@beta.com";
    protected const string SeedPassword  = "Password@123";

    protected static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client  = factory.CreateClient();
    }

    // ── Auth helpers ──────────────────────────────────────────────────────────

    protected async Task<string> LoginAsync(string email = AlphaEmail, string password = SeedPassword)
    {
        var resp = await Client.PostAsJsonAsync("/api/auth/login", new { email, password });
        resp.EnsureSuccessStatusCode();
        var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("accessToken").GetString()!;
    }

    protected HttpClient AuthorizedClient(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // ── Database helpers ──────────────────────────────────────────────────────

    /// <summary>Runs an action against the AppDbContext in a scoped service scope.</summary>
    protected async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await action(db);
    }

    // ── JSON helpers ──────────────────────────────────────────────────────────

    protected static JsonElement ParseJson(string json) =>
        JsonDocument.Parse(json).RootElement;

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        ParseJson(await response.Content.ReadAsStringAsync());

    // ── Unique test data ──────────────────────────────────────────────────────

    /// <summary>Generates a unique 11-digit CPF for each test call.</summary>
    protected static string UniqueCpf() =>
        (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 100_000_000_000L)
        .ToString().PadLeft(11, '0');
}

