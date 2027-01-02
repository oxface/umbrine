using Azure.Storage.Blobs;
using Umbrine.Access;
using Umbrine.Access.Persistence.Setup;
using Umbrine.Growth.Persistence.Setup;
using Umbrine.Handbook.Persistence.Setup;
using Umbrine.Hiring.Persistence.Setup;
using Umbrine.Inference.Allowance;
using Umbrine.Migrator;
using Umbrine.Personnel.Persistence.Setup;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting.Persistence;

var builder = Host.CreateApplicationBuilder(args);
var setup = builder.Configuration.GetConnectionString("Setup")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:Setup for the finite migrator."
    );

builder.Services.AddAccessPersistence(setup);
using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();

// Hosts choose logins; modules own migrations, row security policies and table grants.
const string customerLogin = "umbrine_customer";
var customerPassword = builder.Configuration["Runtime:CustomerPassword"];
var customerRole = await DatabaseRoles.ConfigureAsync(
    setup,
    customerLogin,
    customerPassword,
    CancellationToken.None
);
var workerRole = await DatabaseRoles.ConfigureAsync(
    setup,
    "umbrine_access_worker",
    builder.Configuration["Runtime:AccessWorkerPassword"],
    CancellationToken.None
);
var operatorRole = await DatabaseRoles.ConfigureAsync(
    setup,
    "umbrine_operator",
    builder.Configuration["Runtime:OperatorPassword"],
    CancellationToken.None
);
await AccessDatabaseSetup.ApplyAsync(
    scope.ServiceProvider,
    setup,
    customerRole,
    workerRole,
    CancellationToken.None
);

await PersonnelDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await HiringDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await HandbookDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await GrowthDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await ProjectsDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await TimeReportingDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);
await InferenceDatabaseSetup.ApplyAsync(setup, customerRole, CancellationToken.None);

if (customerPassword is { Length: > 0 })
    await RowSecurityVerification.RunAsync(
        setup,
        customerLogin,
        customerPassword,
        CancellationToken.None
    );
else
    Console.WriteLine(
        "Row security was not verified: no customer password is configured (Runtime:CustomerPassword)."
    );

if (operatorRole)
{
    await AccessDatabaseSetup.ProvisionOperatorAsync(setup, CancellationToken.None);
    await InferenceDatabaseSetup.ProvisionOperatorAsync(setup, CancellationToken.None);
    await HandbookDatabaseSetup.ProvisionOperatorAsync(setup, CancellationToken.None);
}

if (builder.Configuration.GetConnectionString("DataProtection") is { Length: > 0 } storage)
{
    await new BlobServiceClient(storage)
        .GetBlobContainerClient("operator-keys")
        .CreateIfNotExistsAsync();
    await new BlobServiceClient(storage)
        .GetBlobContainerClient("customer-keys")
        .CreateIfNotExistsAsync();
}

Console.WriteLine("Selected module migrations and host provisioning completed.");
