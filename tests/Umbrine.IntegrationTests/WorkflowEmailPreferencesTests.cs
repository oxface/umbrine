using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class WorkflowEmailPreferencesTests(FoundationFixture fixture)
{
    [Fact]
    public async Task Unit_ChangingWorkflowEmailPreference_ScopesDeliveryToTheSelectedOrganization()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var user = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(user.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var primary = await organizations.CreateAsync("Primary company", cancellationToken);
        var secondary = await organizations.CreateAsync("Another company", cancellationToken);
        await using var primaryScope = fixture.Services(user.Id, primary.Id);
        await using var secondaryScope = fixture.Services(user.Id, secondary.Id);
        var audience = primaryScope.GetRequiredService<INotificationAudience>();
        var primaryPreference = primaryScope.GetRequiredService<IWorkflowEmailPreferences>();
        var secondaryPreference = secondaryScope.GetRequiredService<IWorkflowEmailPreferences>();
        const string address = "workflow-preferences@example.test";
        await audience.RecordVerifiedEmailAsync(user.Id, address, cancellationToken);

        Assert.True((await primaryPreference.GetAsync(cancellationToken)).EmailEnabled);
        Assert.Equal(
            address,
            (await audience.FindEmailTargetAsync(primary.Id, user.Id, cancellationToken))?.Address
        );
        await primaryPreference.SaveAsync(new(false), cancellationToken);
        Assert.False((await primaryPreference.GetAsync(cancellationToken)).EmailEnabled);
        Assert.True((await secondaryPreference.GetAsync(cancellationToken)).EmailEnabled);
        Assert.Empty(
            await audience.ListRecipientsAsync(primary.Id, Guid.Empty, 50, cancellationToken)
        );
        Assert.Null(await audience.FindEmailTargetAsync(primary.Id, user.Id, cancellationToken));
        Assert.Equal(
            address,
            (await audience.FindEmailTargetAsync(secondary.Id, user.Id, cancellationToken))?.Address
        );

        await primaryPreference.SaveAsync(new(true), cancellationToken);
        Assert.Equal(
            user.Id,
            Assert
                .Single(
                    await audience.ListRecipientsAsync(
                        primary.Id,
                        Guid.Empty,
                        50,
                        cancellationToken
                    )
                )
                .UserId
        );
    }
}
