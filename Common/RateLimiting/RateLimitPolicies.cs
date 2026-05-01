namespace desafioMyde.Common.RateLimiting;

/// <summary>
/// Named rate-limit policy identifiers used across controllers.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Strict per-IP limit for the login endpoint — protects against brute-force attacks.
    /// 10 attempts / 60 s per IP address.
    /// </summary>
    public const string Auth = "rl-auth";

    /// <summary>
    /// Standard limit for all authenticated API routes.
    /// 100 requests / 60 s per authenticated user (falls back to IP when unauthenticated).
    /// </summary>
    public const string Api = "rl-api";

    /// <summary>
    /// Relaxed limit for the webhook endpoint — the bank may send bursts of callbacks.
    /// 120 requests / 60 s per IP address.
    /// </summary>
    public const string Webhook = "rl-webhook";
}

