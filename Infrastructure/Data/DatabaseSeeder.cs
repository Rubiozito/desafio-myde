using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace desafioMyde.Infrastructure.Data;

/// <summary>
/// Seeds initial data: 2 tenants and 2 users (one per tenant).
/// Passwords are hashed with BCrypt. Default password: "Password@123"
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // MigrateAsync only works for relational providers (PostgreSQL).
        // InMemory (used in integration tests) uses EnsureCreated instead.
        if (db.Database.IsRelational())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        if (await db.Tenants.AnyAsync()) return; // Already seeded

        var tenant1 = new Tenant { Id = Guid.NewGuid(), Name = "Empresa Alpha", Document = "11222333000181" };
        var tenant2 = new Tenant { Id = Guid.NewGuid(), Name = "Empresa Beta",  Document = "22333444000195" };

        await db.Tenants.AddRangeAsync(tenant1, tenant2);

        // BCrypt hash of "Password@123"
        var passwordHash = BCrypt.Net.BCrypt.HashPassword("Password@123", workFactor: 11);

        var user1 = new User
        {
            Id = Guid.NewGuid(), TenantId = tenant1.Id,
            Name = "Admin Alpha", Email = "admin@alpha.com",
            PasswordHash = passwordHash, Role = UserRole.Admin
        };
        var user2 = new User
        {
            Id = Guid.NewGuid(), TenantId = tenant2.Id,
            Name = "Admin Beta", Email = "admin@beta.com",
            PasswordHash = passwordHash, Role = UserRole.Admin
        };

        await db.Users.AddRangeAsync(user1, user2);
        await db.SaveChangesAsync();
    }
}

