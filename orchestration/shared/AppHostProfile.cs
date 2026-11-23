namespace Umbrine.Orchestration;

public sealed record AppHostProfile(bool PersistData, string DatabaseName)
{
    public int? ServerHttpPort { get; init; }
    public int? ServerHttpsPort { get; init; }
    public int? OrganizationPortalHttpsPort { get; init; }
    public int? PersonnelPortalHttpsPort { get; init; }
    public int? EmployeePortalHttpsPort { get; init; }
    public int? ProjectsPortalHttpsPort { get; init; }
    public int? GrowthPortalHttpsPort { get; init; }
    public int? HelpPortalHttpsPort { get; init; }
    public int? HiringPortalHttpsPort { get; init; }
    public int? OperatorPortalHttpsPort { get; init; }
    public int? OperatorHttpsPort { get; init; }
    public int? OperatorHttpPort { get; init; }
    public int? IdentityHttpPort { get; init; }
    public int? IdentityManagementPort { get; init; }
    public int? MailHttpPort { get; init; }
    public int? MailSmtpPort { get; init; }
    public int? PostgresPort { get; init; }
    public int? PgAdminPort { get; init; }
    public int? StorageBlobPort { get; init; }
    public int? StorageQueuePort { get; init; }
    public int? StorageTablePort { get; init; }

    public static AppHostProfile Local { get; } =
        new(true, "umbrine")
        {
            ServerHttpPort = 17080,
            ServerHttpsPort = 17444,
            OrganizationPortalHttpsPort = 17443,
            PersonnelPortalHttpsPort = 17445,
            HiringPortalHttpsPort = 17446,
            GrowthPortalHttpsPort = 17449,
            EmployeePortalHttpsPort = 17451,
            ProjectsPortalHttpsPort = 17452,
            HelpPortalHttpsPort = 17450,
            OperatorPortalHttpsPort = 17447,
            OperatorHttpsPort = 17448,
            OperatorHttpPort = 17090,
            IdentityHttpPort = 17081,
            IdentityManagementPort = 17082,
            MailHttpPort = 17025,
            MailSmtpPort = 17026,
            PostgresPort = 17032,
            PgAdminPort = 17033,
            StorageBlobPort = 17010,
            StorageQueuePort = 17011,
            StorageTablePort = 17012,
        };

    // Native endpoint references supply the allocated ports to proxies, callbacks and tests.
    public static AppHostProfile EndToEnd { get; } = new(false, "umbrine_e2e");
}
