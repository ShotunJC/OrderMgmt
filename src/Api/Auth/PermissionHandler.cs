using Microsoft.AspNetCore.Authorization;

namespace Api.Auth;

public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // multiple claims: permissions=Orders.Read, permissions=Orders.Write...
        var has = context.User.Claims
            .Where(c => c.Type == "permissions")
            .Select(c => c.Value)
            .Contains(requirement.Permission, StringComparer.OrdinalIgnoreCase);

        if (has) context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
