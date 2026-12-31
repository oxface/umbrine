using Gloaming.Messaging.EntityFrameworkCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.Access;
using Umbrine.Access.Persistence;
using Umbrine.Hosting;
using Umbrine.Hosting.Email;
using Umbrine.ServiceDefaults;

namespace Umbrine.Worker;

public static class WorkerProgram
{
    public static async Task Main(string[] args) => await CreateBuilder(args).Build().RunAsync();

    /// <summary>
    /// Composes the invitation delivery host. It holds only the invitation Data Protection ring,
    /// never the customer web ring. Tests build the same composition to inspect its services.
    /// </summary>
    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.AddServiceDefaults();
        var connection = builder.Configuration.GetConnectionString("Access")
            ?? throw new InvalidOperationException(
                "Configure ConnectionStrings:Access for the worker."
            );
        builder.Services.AddAccessDelivery(connection);
        InvitationProtection.Configure(builder);
        builder.AddInvitationEmail();
        builder.Services.AddOutboxWorker<AccessDbContext>(
            new OutboxWorkerOptions(TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(1))
        );
        builder.Services.Configure<HostOptions>(options =>
            options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost
        );
        return builder;
    }
}
