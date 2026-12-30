using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Messaging.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.Access;
using Umbrine.Access.Persistence;
using Umbrine.Hosting;
using Umbrine.Hosting.Email;
using Umbrine.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();
var connection = builder.Configuration.GetConnectionString("Access")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:Access for the worker.");
builder.Services.AddAccessDelivery(connection);
CustomerDataProtection.Configure(builder);
builder.AddInvitationEmail();
builder.Services.AddEfOutboxConnectionSource<AccessDbContext>();
builder.Services.AddOutboxWorker<AccessDbContext>(
    new WorkerPollingOptions
    {
        IdleDelay = TimeSpan.FromMilliseconds(200),
        FailureDelay = TimeSpan.FromSeconds(1),
    }
);
builder.Services.Configure<HostOptions>(options =>
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost
);
await builder.Build().RunAsync();
