namespace Unfollowers.Identity.Domain.Sessions;

/// <summary>
/// Opaque refresh token (only its hash is stored). Tokens form a family (SessionId): one family = one login.
/// Rotation: every use marks the token used and issues a successor in the same family.
/// </summary>
public sealed class RefreshToken
{
    private RefreshToken() { }

    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid UserId { get; private set; }
    public byte[] TokenHash { get; private set; } = [];
    public string? DeviceId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    /// <summary>Hard end of the whole session family (absolute lifetime).</summary>
    public DateTimeOffset SessionExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Issue(Guid sessionId, Guid userId, byte[] hash, string? deviceId,
        DateTimeOffset now, TimeSpan idleLifetime, DateTimeOffset sessionExpiresAt)
    {
        var idleEnd = now + idleLifetime;
        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            SessionId = sessionId,
            UserId = userId,
            TokenHash = hash,
            DeviceId = deviceId,
            CreatedAt = now,
            ExpiresAt = idleEnd < sessionExpiresAt ? idleEnd : sessionExpiresAt,
            SessionExpiresAt = sessionExpiresAt,
        };
    }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;
    public void MarkUsed(DateTimeOffset now) => UsedAt = now;
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
