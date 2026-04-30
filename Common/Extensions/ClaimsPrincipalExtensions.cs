using System.Security.Claims;

namespace desafioMyde.Common.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static (Guid TenantId, Guid UserId) GetTenantAndUser(this ClaimsPrincipal user)
    {
        var tenantIdClaim = user.FindFirstValue("tenant_id")
            ?? throw new UnauthorizedAccessException("tenant_id claim is missing.");
        var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("sub claim is missing.");

        return (Guid.Parse(tenantIdClaim), Guid.Parse(userIdClaim));
    }
}

