namespace Umbrine.Orchestration;

public sealed record AppHostProfile(
    bool PersistData,
    string DatabaseName,
    int ServerHttpsPort,
    int OrganizationPortalHttpsPort,
    int IdentityHttpPort,
    int MailHttpPort
)
{
    public static AppHostProfile Local { get; } = new(true, "umbrine", 17444, 17443, 17081, 17025);

    public static AppHostProfile EndToEnd { get; } =
        new(false, "umbrine_e2e", 18444, 18443, 18081, 18025);
}
