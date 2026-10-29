using Gloaming.Tenancy.AspNetCore;

namespace Umbrine.Server.Testing;

internal static class BrowserReviewEndpoints
{
    internal static void MapBrowserReviewEnvironment(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            return;
        var profile = app.Configuration["BrowserReview:Environment"];
        if (profile is not ("local" or "e2e"))
            return;
        app.MapGet(
                "/api/development/browser-environment",
                () =>
                    new
                    {
                        Profile = profile,
                        Inference = app.Configuration.GetValue<bool>(
                            "Inference:DeterministicTestClient"
                        )
                            ? "deterministic"
                            : "configured-provider",
                    }
            )
            .AllowAnonymous()
            .AllowTenantless()
            .ExcludeFromDescription();
    }
}
