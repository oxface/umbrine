using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.Workforce;

internal static class OperationsEndpoints
{
    internal static void Map(WebApplication app)
    {
        app.MapGet(
                "/auth/login",
                (string? returnUrl) =>
                {
                    var destination =
                        returnUrl?.StartsWith("~/", StringComparison.Ordinal) == true
                            ? returnUrl[1..]
                            : returnUrl;

                    return Results.Challenge(
                        new AuthenticationProperties
                        {
                            RedirectUri = RedirectHttpResult.IsLocalUrl(destination)
                                ? destination
                                : "/",
                        },
                        [StaffAuthentication.Oidc]
                    );
                }
            )
            .ExcludeFromDescription();
        app.MapPost(
                "/auth/logout",
                () =>
                    Results.SignOut(
                        new AuthenticationProperties { RedirectUri = "/" },
                        [
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            StaffAuthentication.Oidc,
                        ]
                    )
            )
            .RequireAuthorization()
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .ExcludeFromDescription();
        app.MapGet(
                "/api/session",
                (HttpContext context, IAntiforgery antiforgery) =>
                    new StaffSession(
                        Identity(context.User),
                        context.User.FindFirstValue("name") ?? context.User.FindFirstValue("sub")!,
                        context.User.HasClaim("roles", "umbrine.allowances.manage"),
                        context.User.HasClaim("roles", StaffAuthentication.AvailabilityRole),
                        context.User.HasClaim("roles", StaffAuthentication.CapabilitiesRole),
                        context.User.HasClaim("roles", StaffAuthentication.SupportRole),
                        antiforgery.GetAndStoreTokens(context).RequestToken!
                    )
            )
            .RequireAuthorization(StaffAuthentication.Read)
            .WithName("GetStaffSession");
        var operations = app.MapGroup("/api/operations")
            .RequireAuthorization(StaffAuthentication.Read);
        operations
            .MapGet(
                "/organizations",
                (
                    string? search,
                    int? pageIndex,
                    int? pageSize,
                    IOrganizationOperationsDirectory directory,
                    CancellationToken token
                ) =>
                    directory.ListAsync(
                        search,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        token
                    )
            )
            .WithName("ListOperationsOrganizations");
        operations
            .MapGet(
                "/installation",
                (IAllowanceAdministration policies, CancellationToken token) =>
                    policies.GetAsync("installation", token)
            )
            .WithName("GetInstallationAllowance");
        operations
            .MapPut(
                "/installation",
                (
                    ChangeAllowance change,
                    HttpContext context,
                    IAllowanceAdministration policies,
                    CancellationToken token
                ) => policies.ChangeAsync("installation", change, Actor(context.User), token)
            )
            .RequireAuthorization(StaffAuthentication.Manage)
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .WithName("ChangeInstallationAllowance");
        operations
            .MapGet(
                "/installation/history",
                (
                    int? pageIndex,
                    int? pageSize,
                    IAllowanceAdministration policies,
                    CancellationToken token
                ) =>
                    policies.HistoryAsync(
                        "installation",
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        token
                    )
            )
            .WithName("GetInstallationAllowanceHistory");
        var organization = operations.MapGroup("/organizations/{slug}");
        organization.AddEndpointFilter(
            async (context, next) =>
            {
                var directory =
                    context.HttpContext.RequestServices.GetRequiredService<IOrganizationOperationsDirectory>();
                var entry = await directory.FindAsync(
                    (string)context.HttpContext.Request.RouteValues["slug"]!,
                    context.HttpContext.RequestAborted
                );
                if (entry is null)
                    return Results.Problem(
                        statusCode: 404,
                        type: "urn:umbrine:problem:organization-not-found"
                    );
                context.HttpContext.Items[typeof(OperationsOrganization)] = entry;
                return await next(context);
            }
        );
        organization
            .MapGet(
                "",
                (string slug, HttpContext context) =>
                    TypedResults.Ok(
                        (OperationsOrganization)context.Items[typeof(OperationsOrganization)]!
                    )
            )
            .WithName("GetOperationsOrganization");
        organization
            .MapGet(
                "/allowance",
                (
                    string slug,
                    HttpContext context,
                    IAllowanceAdministration policies,
                    CancellationToken token
                ) => policies.GetAsync(Scope(context), token)
            )
            .WithName("GetOrganizationAllowance");
        organization
            .MapPut(
                "/allowance",
                (
                    string slug,
                    ChangeAllowance change,
                    HttpContext context,
                    IAllowanceAdministration policies,
                    CancellationToken token
                ) => policies.ChangeAsync(Scope(context), change, Actor(context.User), token)
            )
            .RequireAuthorization(StaffAuthentication.Manage)
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .WithName("ChangeOrganizationAllowance");
        organization
            .MapGet(
                "/allowance/history",
                (
                    string slug,
                    HttpContext context,
                    int? pageIndex,
                    int? pageSize,
                    IAllowanceAdministration policies,
                    CancellationToken token
                ) =>
                    policies.HistoryAsync(
                        Scope(context),
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        token
                    )
            )
            .WithName("GetOrganizationAllowanceHistory");
        OrganizationAvailabilityEndpoints.Map(organization);
        OperatorV1Endpoints.Map(organization);
    }

    private static string Scope(HttpContext context) =>
        ((OperationsOrganization)context.Items[typeof(OperationsOrganization)]!).Id.ToString("D");

    private static AllowanceAdministrator Actor(ClaimsPrincipal user) =>
        new(
            user.FindFirstValue("iss")!,
            user.FindFirstValue("sub")!,
            user.FindFirstValue("name") ?? user.FindFirstValue("sub")!
        );

    // Display names and CSRF tokens can change independently of the authenticated identity.
    private static string Identity(ClaimsPrincipal user) =>
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(
                        new[] { user.FindFirstValue("iss"), user.FindFirstValue("sub") }
                    )
                )
            )
        );

    internal sealed record StaffSession(
        string Id,
        string Name,
        bool CanManageAllowances,
        bool CanManageOrganizationAvailability,
        bool CanManageCapabilities,
        bool CanManageSupport,
        string CsrfToken
    );
}

internal sealed class ValidateStaffAntiforgery(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        await antiforgery.ValidateRequestAsync(context.HttpContext);
        return await next(context);
    }
}
