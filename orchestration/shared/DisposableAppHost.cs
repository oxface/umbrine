using System.Security.Cryptography;
using System.Text;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace Umbrine.Orchestration;

/// <summary>Configures shutdown and identifies containers owned by a disposable AppHost.</summary>
public static class DisposableAppHost
{
    private const string OwnerLabel = "io.umbrine.aspire.test-owner";
    private const string MachineIdPath = "/etc/machine-id";
    private const string BootIdPath = "/proc/sys/kernel/random/boot_id";

    /// <summary>Call after adding the disposable AppHost's resources.</summary>
    public static void ConfigureCleanup(IDistributedApplicationBuilder builder)
    {
        builder.Configuration["DcpPublisher:WaitForResourceCleanup"] = "true";
        if (!OperatingSystem.IsLinux() || !File.Exists(MachineIdPath) || !File.Exists(BootIdPath))
            return;

        string machine = Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(File.ReadAllText(MachineIdPath).Trim()))
        );
        string boot = File.ReadAllText(BootIdPath).Trim();
        string owner = FormattableString.Invariant($"{machine}/{boot}/{Environment.ProcessId}");
        foreach (var resource in builder.Resources.Where(resource => resource.IsContainer()))
        {
            resource.Annotations.Add(
                new ContainerRuntimeArgsCallbackAnnotation(args =>
                {
                    args.Add("--label");
                    args.Add($"{OwnerLabel}={owner}");
                })
            );
        }
    }
}
