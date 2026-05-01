using desafioMyde.Common.Exceptions;
using desafioMyde.Domain.Entities;
using desafioMyde.Modules.Clients.DTOs;
using desafioMyde.Modules.Clients.Repositories;
using desafioMyde.Modules.Clients.Services;
using FluentAssertions;
using Moq;

namespace desafioMyde.Tests.Services;

public class ClientServiceTests
{
    private readonly Mock<IClientRepository> _repositoryMock;
    private readonly ClientService _sut;

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _userId   = Guid.NewGuid();

    public ClientServiceTests()
    {
        _repositoryMock = new Mock<IClientRepository>();
        _sut = new ClientService(_repositoryMock.Object);
    }

    // ── Test 1 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WhenCpfAlreadyExists_ShouldThrowInvalidOperationException()
    {
        // Arrange — 12345678909 is a mathematically valid CPF
        var request = new CreateClientRequest("João Silva", "12345678909", new DateOnly(1990, 1, 1), "11999999999");
        _repositoryMock
            .Setup(r => r.ExistsByCpfAsync(request.Cpf, _tenantId))
            .ReturnsAsync(true);

        // Act
        var act = async () => await _sut.CreateAsync(request, _tenantId, _userId);

        // Assert
        await act.Should().ThrowAsync<DuplicatedItemException>()
            .WithMessage($"*{request.Cpf}*");
    }

    // ── Test 2 — CPF validation ───────────────────────────────────────────────

    [Theory]
    [InlineData("00000000000")]   // all same digits
    [InlineData("12345678901")]   // fails check digit
    [InlineData("99999999999")]   // all same digits
    [InlineData("1234")]          // too short
    [InlineData("")]              // empty
    [InlineData("abcdefghijk")]   // non-digits
    public async Task CreateAsync_WhenCpfIsInvalid_ShouldThrowBusinessRuleException(string invalidCpf)
    {
        // Arrange
        var request = new CreateClientRequest("Test User", invalidCpf, new DateOnly(1990, 1, 1), "11999999999");

        // Act
        var act = async () => await _sut.CreateAsync(request, _tenantId, _userId);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .WithMessage($"*{invalidCpf}*");

        _repositoryMock.Verify(r => r.ExistsByCpfAsync(It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    // ── Test 3 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_WhenCpfIsUnique_ShouldReturnClientResponse()
    {
        // Arrange
        var request = new CreateClientRequest("Maria Souza", "98765432100", new DateOnly(1985, 6, 15), "21988888888");

        _repositoryMock.Setup(r => r.ExistsByCpfAsync(request.Cpf, _tenantId)).ReturnsAsync(false);
        _repositoryMock.Setup(r => r.AddAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _repositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.CreateAsync(request, _tenantId, _userId);

        // Assert
        result.Should().NotBeNull();
        result.Cpf.Should().Be(request.Cpf);
        result.Name.Should().Be(request.Name);
        result.TenantId.Should().Be(_tenantId);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Client>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    // ── Test 3 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WhenClientExistsForTenant_ShouldReturnClientResponse()
    {
        // Arrange
        var client = new Client
        {
            Id = Guid.NewGuid(), TenantId = _tenantId,
            Name = "Pedro Costa", Cpf = "11122233344",
            BirthDate = new DateOnly(1995, 3, 20), Phone = "31977777777",
            CreatedBy = _userId
        };
        _repositoryMock.Setup(r => r.GetByIdAsync(client.Id, _tenantId)).ReturnsAsync(client);

        // Act
        var result = await _sut.GetByIdAsync(client.Id, _tenantId);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(client.Id);
        result.Name.Should().Be(client.Name);
    }

    // ── Test 4 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WhenClientBelongsToAnotherTenant_ShouldReturnNull()
    {
        // Arrange — repository returns null because tenantId filter doesn't match
        _repositoryMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _tenantId))
            .ReturnsAsync((Client?)null);

        // Act
        var result = await _sut.GetByIdAsync(Guid.NewGuid(), _tenantId);

        // Assert — tenant isolation: null instead of another tenant's client
        result.Should().BeNull();
    }

    // ── Test 5 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_WhenClientNotFound_ShouldReturnNull()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _tenantId))
            .ReturnsAsync((Client?)null);

        // Act
        var result = await _sut.UpdateAsync(Guid.NewGuid(), new UpdateClientRequest("Novo Nome", null, null), _tenantId);

        // Assert
        result.Should().BeNull();
        _repositoryMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    // ── Test 6 ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_WhenClientExists_ShouldUpdateAndReturnResponse()
    {
        // Arrange
        var client = new Client
        {
            Id = Guid.NewGuid(), TenantId = _tenantId,
            Name = "Nome Antigo", Cpf = "55566677788",
            BirthDate = new DateOnly(1990, 1, 1), Phone = "11900000000",
            CreatedBy = _userId
        };
        _repositoryMock.Setup(r => r.GetByIdAsync(client.Id, _tenantId)).ReturnsAsync(client);
        _repositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _repositoryMock.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.UpdateAsync(client.Id, new UpdateClientRequest("Nome Novo", null, "11911111111"), _tenantId);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Nome Novo");
        result.Phone.Should().Be("11911111111");
        _repositoryMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}

