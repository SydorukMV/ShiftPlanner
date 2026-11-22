using Microsoft.AspNetCore.Authorization;

namespace ShiftPlanner.Api.Authorization;

public sealed class OwnerOrManagerRequirement : IAuthorizationRequirement;

public sealed record EmployeeOwnedResource(string OwnerEmail);

public sealed class OwnerOrManagerHandler : AuthorizationHandler<OwnerOrManagerRequirement, EmployeeOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OwnerOrManagerRequirement requirement,
        EmployeeOwnedResource resource)
    {
        var email = context.User.FindFirst("email")?.Value;
        var isOwner = email is not null && string.Equals(email, resource.OwnerEmail, StringComparison.OrdinalIgnoreCase);

        if (isOwner || context.User.IsInRole(AppRoles.Manager) || context.User.IsInRole(AppRoles.Admin))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
