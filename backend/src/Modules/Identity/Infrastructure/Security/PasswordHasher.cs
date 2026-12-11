using Microsoft.AspNetCore.Identity;
using Unfollowers.Identity.Application.Abstractions;

namespace Unfollowers.Identity.Infrastructure.Security;

/// <summary>
/// PBKDF2 via ASP.NET Core's hasher (the documented fallback in ADR-0009; Argon2id is decision D-10/T2, still open).
/// Sits behind <see cref="IPasswordHasher"/> so the algorithm can change without touching callers; rehash-on-login is supported.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : Application.Abstractions.IPasswordHasher
{
    private static readonly object Dummy = new();
    private readonly PasswordHasher<object> _inner = new();

    public string Hash(string password) => _inner.HashPassword(Dummy, password);

    public (bool Valid, bool NeedsRehash) Verify(string hash, string password)
    {
        var r = _inner.VerifyHashedPassword(Dummy, hash, password);
        return r switch
        {
            PasswordVerificationResult.Success => (true, false),
            PasswordVerificationResult.SuccessRehashNeeded => (true, true),
            _ => (false, false),
        };
    }
}
