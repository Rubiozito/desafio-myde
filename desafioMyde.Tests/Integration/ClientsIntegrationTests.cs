using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace desafioMyde.Tests.Integration;

public class ClientsIntegrationTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    // ── POST /api/clients ─────────────────────────────────────────────────────

    [Fact]
    public async Task CreateClient_WithoutAuth_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/api/clients",
            new { name = "Test", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11999999999" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateClient_WithValidData_Returns201WithClient()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);
        var cpf   = UniqueCpf();

        var response = await http.PostAsJsonAsync("/api/clients",
            new { name = "Ana Lima", cpf, birthDate = "1995-07-20", phone = "21988880001" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await ReadJsonAsync(response);
        body.GetProperty("id").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("cpf").GetString().Should().Be(cpf);
        body.GetProperty("name").GetString().Should().Be("Ana Lima");
    }

    [Fact]
    public async Task CreateClient_WithDuplicateCpf_Returns400()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);
        var cpf   = UniqueCpf();
        var body  = new { name = "Dup", cpf, birthDate = "1990-01-01", phone = "11000000000" };

        var first  = await http.PostAsJsonAsync("/api/clients", body);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await http.PostAsJsonAsync("/api/clients", body);
        second.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var err = await ReadJsonAsync(second);
        err.GetProperty("title").GetString().Should().Be("Duplicated Item");
    }

    // ── GET /api/clients ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetClients_ReturnsPaginatedResultsForOwnTenant()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        // Create 2 clients
        for (var i = 0; i < 2; i++)
            await http.PostAsJsonAsync("/api/clients",
                new { name = $"Client {i}", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11000000000" });

        var response = await http.GetAsync("/api/clients?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await ReadJsonAsync(response);
        body.GetProperty("items").GetArrayLength().Should().BeGreaterThan(0);
        body.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);
        body.GetProperty("page").GetInt32().Should().Be(1);
    }

    // ── GET /api/clients/{id} ─────────────────────────────────────────────────

    [Fact]
    public async Task GetClientById_WithCorrectTenant_Returns200()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        var created = await (await http.PostAsJsonAsync("/api/clients",
            new { name = "By ID Test", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11000000000" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var id = created.GetProperty("id").GetString();

        var response = await http.GetAsync($"/api/clients/{id}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await ReadJsonAsync(response);
        body.GetProperty("id").GetString().Should().Be(id);
    }

    [Fact]
    public async Task GetClientById_FromAnotherTenant_Returns404_MultiTenancyIsolation()
    {
        // Alpha creates a client
        var alphaToken = await LoginAsync(AlphaEmail);
        var alphaHttp  = AuthorizedClient(alphaToken);
        var created = await (await alphaHttp.PostAsJsonAsync("/api/clients",
            new { name = "Alpha Client", cpf = UniqueCpf(), birthDate = "1985-05-10", phone = "11000000000" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var clientId = created.GetProperty("id").GetString();

        // Beta tries to access Alpha's client
        var betaToken = await LoginAsync(BetaEmail);
        var betaHttp  = AuthorizedClient(betaToken);

        var response = await betaHttp.GetAsync($"/api/clients/{clientId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── PUT /api/clients/{id} ─────────────────────────────────────────────────

    [Fact]
    public async Task UpdateClient_ChangesNameAndPhone_Returns200()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        var created = await (await http.PostAsJsonAsync("/api/clients",
            new { name = "Original Name", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11000000001" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var id = created.GetProperty("id").GetString();

        var response = await http.PutAsJsonAsync($"/api/clients/{id}",
            new { name = "Updated Name", birthDate = "1990-01-01", phone = "21999999999" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("name").GetString().Should().Be("Updated Name");
        body.GetProperty("phone").GetString().Should().Be("21999999999");
    }

    [Fact]
    public async Task UpdateClient_WithWrongTenant_Returns404()
    {
        // Alpha creates client
        var alphaHttp = AuthorizedClient(await LoginAsync(AlphaEmail));
        var created = await (await alphaHttp.PostAsJsonAsync("/api/clients",
            new { name = "Alpha Only", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11000000000" }))
            .Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var id = created.GetProperty("id").GetString();

        // Beta tries to update
        var betaHttp = AuthorizedClient(await LoginAsync(BetaEmail));
        var response = await betaHttp.PutAsJsonAsync($"/api/clients/{id}",
            new { name = "Hacker", birthDate = "1990-01-01", phone = "00000000000" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}

