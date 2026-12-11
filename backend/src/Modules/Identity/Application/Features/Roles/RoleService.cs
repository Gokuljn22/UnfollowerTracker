using Unfollowers.Identity.Application.Abstractions;
using Unfollowers.Identity.Domain.Roles;
using Unfollowers.SharedKernel;

namespace Unfollowers.Identity.Application.Features.Roles;

public interface IRoleService
{
    Task<Result<IReadOnlyList<RoleDto>>> ListAsync(CancellationToken ct);
    Task<Result<RoleDto>> GetAsync(Guid id, CancellationToken ct);
    Task<Result<RoleDto>> CreateAsync(CreateRoleRequest request, CancellationToken ct);
    Task<Result<RoleDto>> UpdateAsync(Guid id, UpdateRoleRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct);
}

public sealed class RoleService(IRoleRepository roles, IUnitOfWork uow, IClock clock) : IRoleService
{
    private static readonly Error NotFound = Error.NotFound("role.not_found", "Role not found.");

    public async Task<Result<IReadOnlyList<RoleDto>>> ListAsync(CancellationToken ct)
    {
        var list = await roles.ListAsync(ct);
        var dtos = new List<RoleDto>();
        foreach (var r in list) dtos.Add(new RoleDto(r.Id, r.Name, r.Description, r.IsSystem, await roles.UserCountAsync(r.Id, ct)));
        return Result.Success<IReadOnlyList<RoleDto>>(dtos);
    }

    public async Task<Result<RoleDto>> GetAsync(Guid id, CancellationToken ct)
    {
        var role = await roles.GetByIdAsync(id, ct);
        return role is null ? NotFound : await ToDtoAsync(role, ct);
    }

    public async Task<Result<RoleDto>> CreateAsync(CreateRoleRequest r, CancellationToken ct)
    {
        if (Validation.RoleName(r.Name) is { } e1) return e1;
        if (Validation.RoleDescription(r.Description) is { } e2) return e2;
        if (await roles.NameExistsAsync(r.Name, null, ct)) return Error.Conflict("role.name_taken", "A role with this name already exists.");
        var role = Role.Create(r.Name, r.Description, isSystem: false, clock.UtcNow);
        roles.Add(role);
        await uow.SaveChangesAsync(ct);
        return await ToDtoAsync(role, ct);
    }

    public async Task<Result<RoleDto>> UpdateAsync(Guid id, UpdateRoleRequest r, CancellationToken ct)
    {
        if (Validation.RoleName(r.Name) is { } e1) return e1;
        if (Validation.RoleDescription(r.Description) is { } e2) return e2;
        var role = await roles.GetByIdAsync(id, ct);
        if (role is null) return NotFound;
        if (role.IsSystem && Role.Normalize(r.Name) != role.NormalizedName)
            return Error.Conflict("role.system_immutable", "System roles cannot be renamed.");
        if (await roles.NameExistsAsync(r.Name, id, ct)) return Error.Conflict("role.name_taken", "A role with this name already exists.");
        role.Update(r.Name, r.Description);
        await uow.SaveChangesAsync(ct);
        return await ToDtoAsync(role, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var role = await roles.GetByIdAsync(id, ct);
        if (role is null) return NotFound;
        if (role.IsSystem) return Error.Conflict("role.system_immutable", "System roles cannot be deleted.");
        if (await roles.UserCountAsync(id, ct) > 0)
            return Error.Conflict("role.in_use", "The role is assigned to users. Remove it from them first.");
        roles.Remove(role);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<RoleDto> ToDtoAsync(Role r, CancellationToken ct) =>
        new(r.Id, r.Name, r.Description, r.IsSystem, await roles.UserCountAsync(r.Id, ct));
}
