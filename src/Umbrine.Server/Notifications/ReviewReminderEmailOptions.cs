using Umbrine.Hosting.Email;

namespace Umbrine.Server.Notifications;

internal sealed class ReviewReminderEmailOptions
{
    public string GrowthOrigin { get; set; } = "";
    public string EmployeeOrigin { get; set; } = "";
    public string PersonnelOrigin { get; set; } = "";
    public TimeSpan ScanInterval { get; set; } = TimeSpan.FromMinutes(5);

    internal static void Configure(WebApplicationBuilder builder)
    {
        if (!builder.Configuration.GetValue<bool>("ReviewReminderEmail:Enabled"))
            return;

        builder.AddManagedEmail();
        builder
            .Services.AddOptions<ReviewReminderEmailOptions>()
            .BindConfiguration("ReviewReminderEmail")
            .Validate(
                value => EmailRegistration.IsHttpsOrigin(value.GrowthOrigin),
                "Configure ReviewReminderEmail:GrowthOrigin as the HTTPS Growth portal origin."
            )
            .Validate(
                value => EmailRegistration.IsHttpsOrigin(value.EmployeeOrigin),
                "Configure ReviewReminderEmail:EmployeeOrigin as the HTTPS Employee portal origin."
            )
            .Validate(
                value => EmailRegistration.IsHttpsOrigin(value.PersonnelOrigin),
                "Configure ReviewReminderEmail:PersonnelOrigin as the HTTPS Personnel portal origin."
            )
            .Validate(
                value => value.ScanInterval >= TimeSpan.FromSeconds(1),
                "ReviewReminderEmail:ScanInterval must be at least one second."
            )
            .ValidateOnStart();
        builder.Services.AddHostedService<ReviewReminderEmail>();
    }
}
