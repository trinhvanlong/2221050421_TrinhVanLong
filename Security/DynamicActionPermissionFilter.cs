using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace BaiThi.Security;

public sealed class DynamicActionPermissionFilter(IActionPermissionService permissions) : IAsyncAuthorizationFilter
{
    private static readonly HashSet<string> ExcludedControllers =
        new(["Account", "Accounts", "Auth", "Authentication"], StringComparer.OrdinalIgnoreCase);

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var endpoint = context.HttpContext.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            return;
        }

        var controller = context.RouteData.Values["controller"]?.ToString();
        var action = context.RouteData.Values["action"]?.ToString();
        if (string.IsNullOrWhiteSpace(controller) ||
            string.IsNullOrWhiteSpace(action) ||
            ExcludedControllers.Contains(controller) ||
            context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult();
            }
            return;
        }

        var roles = context.HttpContext.User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToArray();
        var area = context.RouteData.Values["area"]?.ToString();
        if (!await permissions.IsAllowedAsync(controller, action, area, roles, context.HttpContext.RequestAborted))
        {
            context.Result = new ForbidResult();
        }
    }
}

public sealed class DynamicAuthorizeAttribute : TypeFilterAttribute
{
    public DynamicAuthorizeAttribute() : base(typeof(DynamicActionPermissionFilter)) { }
}

public sealed record DynamicPermissionRequirement(string ControllerName, string ActionName, string? AreaName) : IAuthorizationRequirement;

public sealed class DynamicPermissionHandler(IActionPermissionService permissions) : IAuthorizationHandler
{
    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        var requirement = context.PendingRequirements.OfType<DynamicPermissionRequirement>().FirstOrDefault();
        if (requirement is null)
        {
            return;
        }

        var roles = context.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray();
        if (await permissions.IsAllowedAsync(
                requirement.ControllerName,
                requirement.ActionName,
                requirement.AreaName,
                roles))
        {
            context.Succeed(requirement);
        }
    }
}
