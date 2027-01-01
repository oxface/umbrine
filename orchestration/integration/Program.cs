namespace Umbrine.Integration.AppHost;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = DistributedApplication.CreateBuilder(args);
        builder.Configuration["ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE"] ??= "29000-29999";
        builder
            .AddPostgres("postgres")
            // renovate: datasource=docker depName=postgres
            .WithImageTag("18.6");
        await builder.Build().RunAsync();
    }
}
