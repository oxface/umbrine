using Gloaming.Messaging.EntityFrameworkCore.Hosting;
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
var connection = new Npgsql.NpgsqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Access")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Access for the worker.")
);
if (builder.Configuration["Runtime:AccessWorkerPassword"] is { Length: > 0 } password)
    connection.Password = password;
builder.Services.AddAccessDelivery(connection.ConnectionString);
CustomerDataProtection.Configure(builder);
builder.AddInvitationEmail();
builder.Services.AddOutboxWorker<AccessDbContext>(
    new OutboxWorkerOptions(TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(1))
);
builder.Services.Configure<HostOptions>(options =>
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost
);
await builder.Build().RunAsync();
