using Umbrine.Growth.Contracts;
using Umbrine.Server.Notifications;

namespace Umbrine.IntegrationTests;

public sealed class ReviewReminderEmailTests
{
    [Fact]
    public void Unit_PreparationDueEmail_LinksTheEmployeeByOpaqueIdInsteadOfTheSlug()
    {
        var personId = Guid.CreateVersion7();
        var notice = new GrowthNotification(
            new(GrowthNotificationKind.PreparationDue, personId, "20310331"),
            "Reviewed employee",
            new DateOnly(2031, 3, 31),
            new("reviewed-employee-slug", new DateOnly(2031, 3, 31), false),
            null
        );

        var message = ReviewReminderEmail.ReviewMessage(
            notice,
            "/organizations/acme/performance-reviews",
            "/organizations/acme/performance-reviews/result"
        );

        Assert.Equal(
            $"/organizations/acme/performance-reviews?section=schedule&person={personId:D}",
            message.Path
        );
        Assert.DoesNotContain("reviewed-employee-slug", message.Path);
    }
}
