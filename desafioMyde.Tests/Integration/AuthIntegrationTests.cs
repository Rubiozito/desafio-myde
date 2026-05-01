using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace desafioMyde.Tests.Integration;

public class AuthIntegrationTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithAccessToken()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new { email = AlphaEmail, password = SeedPassword });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await ReadJsonAsync(response);
        body.GetProperty("accessToken").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("tokenType").GetString().Should().Be("Bearer");
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new { email = AlphaEmail, password = "WrongPassword!" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithNonExistentEmail_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new { email = "ninguem@nowhere.com", password = SeedPassword });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithBetaTenantCredentials_Returns200WithToken()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new { email = BetaEmail, password = SeedPassword });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("accessToken").GetString().Should().NotBeNullOrEmpty();
    }
}

