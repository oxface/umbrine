using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Umbrine.AppHostTests;

public sealed class DisposableAppHostTests
{
    [Fact]
    public async Task E2EAppHost_ContainerResources_ReceiveCleanupOwnership()
    {
        Assert.SkipUnless(
            OperatingSystem.IsLinux()
                && File.Exists("/etc/machine-id")
                && File.Exists("/proc/sys/kernel/random/boot_id"),
            "Podman recovery uses Linux machine and boot identifiers."
        );
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_E2E_AppHost>(
                ["--environment=Development"],
                cancellationToken
            );
        Assert.Equal("true", builder.Configuration["DcpPublisher:WaitForResourceCleanup"]);

        var containers = builder.Resources.Where(resource => resource.IsContainer()).ToArray();
        Assert.Contains(containers, resource => resource.Name == "storage");
        foreach (var resource in containers)
        {
            List<object> arguments = [];
            var context = new ContainerRuntimeArgsCallbackContext(arguments, cancellationToken);
            foreach (
                var callback in resource.Annotations.OfType<ContainerRuntimeArgsCallbackAnnotation>()
            )
                await callback.Callback(context);

            Assert.Contains(
                arguments.OfType<string>(),
                value => value.StartsWith("io.umbrine.aspire.test-owner=", StringComparison.Ordinal)
            );
        }
    }
}
