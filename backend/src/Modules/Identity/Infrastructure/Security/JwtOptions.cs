namespace Unfollowers.Identity.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "unfollowers-api";
    public string Audience { get; set; } = "unfollowers-clients";
    public int AccessTokenMinutes { get; set; } = 15;
    /// <summary>ECDSA P-256 private key, PEM (PKCS#8 or SEC1). Required outside Development; supply via secret store, never source control.</summary>
    public string? SigningKeyPem { get; set; }
    public string KeyId { get; set; } = "k1";
    /// <summary>Only honoured in Development: generate an ephemeral key when none is configured (tokens die on restart).</summary>
    public bool AllowEphemeralKey { get; set; }
}
