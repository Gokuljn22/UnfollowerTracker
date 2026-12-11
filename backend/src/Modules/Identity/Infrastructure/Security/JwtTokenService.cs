using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Accounts;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Infrastructure.Security;

/// <summary>Holds the signing key (ES256). Public key is exposed for validation; the private key never leaves this class.</summary>
public sealed class JwtKeyProvider : IDisposable
{
    private readonly ECDsa _ecdsa = ECDsa.Create();
    public JwtKeyProvider(IOptions<JwtOptions> options)
    {
        var o = options.Value;
        if (!string.IsNullOrWhiteSpace(o.SigningKeyPem)) _ecdsa.ImportFromPem(o.SigningKeyPem);
        else if (o.AllowEphemeralKey) _ecdsa.GenerateKey(ECCurve.NamedCurves.nistP256);
        else throw new InvalidOperationException("Jwt:SigningKeyPem is not configured. Provide an ECDSA P-256 private key via the secret store.");
        if (_ecdsa.KeySize != 256) throw new InvalidOperationException("Jwt signing key must be ECDSA P-256 (ES256).");
        SigningKey = new ECDsaSecurityKey(_ecdsa) { KeyId = o.KeyId };
        // Validation key = public half only
        var pub = ECDsa.Create(); pub.ImportSubjectPublicKeyInfo(_ecdsa.ExportSubjectPublicKeyInfo(), out _);
        ValidationKey = new ECDsaSecurityKey(pub) { KeyId = o.KeyId };
    }
    public SecurityKey SigningKey { get; }
    public SecurityKey ValidationKey { get; }
    public void Dispose() => _ecdsa.Dispose();
}

internal sealed class JwtTokenService(JwtKeyProvider keys, IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    public const string SessionClaim = "sid";
    private readonly JwtOptions _o = options.Value;

    public AccessToken CreateAccessToken(User user, IReadOnlyCollection<string> roleNames, Guid sessionId)
    {
        var now = clock.UtcNow;
        var expires = now.AddMinutes(_o.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(SessionClaim, sessionId.ToString()),
        };
        // No plan/entitlement claim by design (ADR-0009 D4). Roles only.
        claims.AddRange(roleNames.Select(r => new Claim("role", r)));
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _o.Issuer,
            Audience = _o.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(keys.SigningKey, SecurityAlgorithms.EcdsaSha256),
        };
        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }

    public (string Token, byte[] Hash) CreateRefreshToken()
    {
        var raw = System.Buffers.Text.Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (raw, HashRefreshToken(raw));
    }

    public byte[] HashRefreshToken(string token) => SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token));
}
