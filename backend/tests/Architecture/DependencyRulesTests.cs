using System.Reflection;
using Xunit;

namespace Unfollowers.Architecture.Tests;

/// <summary>Executable form of Docs/architecture/dependency-rules.md (assembly-reference level).</summary>
public class DependencyRulesTests
{
    private static readonly Assembly Domain = typeof(Unfollowers.Identity.Domain.Accounts.User).Assembly;
    private static readonly Assembly Application = typeof(Unfollowers.Identity.Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(Unfollowers.Identity.Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Shared = typeof(Unfollowers.SharedKernel.Result).Assembly;

    private static string[] Refs(Assembly a) => a.GetReferencedAssemblies().Select(r => r.Name!).ToArray();
    private static string[] Ours(Assembly a) => Refs(a).Where(n => n.StartsWith("Unfollowers.", StringComparison.Ordinal)).ToArray();

    [Fact] public void SharedKernel_references_nothing_of_ours() => Assert.Empty(Ours(Shared));

    [Fact]
    public void Domain_references_only_SharedKernel_and_no_frameworks()
    {
        Assert.All(Ours(Domain), n => Assert.Equal("Unfollowers.SharedKernel", n));   // may reference SharedKernel only
        Assert.DoesNotContain(Refs(Domain), n => n.StartsWith("Microsoft.EntityFrameworkCore") || n.StartsWith("Microsoft.AspNetCore") || n.Contains("Identity.Core"));
    }

    [Fact]
    public void Application_does_not_reference_Infrastructure_EFCore_or_AspNetCore()
    {
        Assert.DoesNotContain("Unfollowers.Identity.Infrastructure", Ours(Application));
        Assert.DoesNotContain(Refs(Application), n => n.StartsWith("Microsoft.EntityFrameworkCore") || n.StartsWith("Microsoft.AspNetCore"));
    }

    [Fact]
    public void Contracts_reference_no_module_internals() =>
        Assert.DoesNotContain(Ours(typeof(Unfollowers.Identity.Contracts.ContractsMarker).Assembly), n => n.Contains(".Domain") || n.Contains(".Application") || n.Contains(".Infrastructure"));

    [Fact]
    public void Domain_types_never_depend_on_application_or_infrastructure_namespaces()
    {
        var bad = Domain.GetTypes().SelectMany(t => t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(f => f.FieldType.Namespace ?? ""))
            .Where(ns => ns.Contains(".Application") || ns.Contains(".Infrastructure"));
        Assert.Empty(bad);
    }

    [Fact]
    public void Infrastructure_exposes_only_registration_and_options_publicly()
    {
        var publicTypes = Infrastructure.GetExportedTypes().Select(t => t.Name).ToHashSet();
        foreach (var internalOnly in new[] { "UserRepository", "RoleRepository", "RefreshTokenRepository", "Pbkdf2PasswordHasher", "JwtTokenService" })
            Assert.DoesNotContain(internalOnly, publicTypes);
    }
}
