using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.Access.Contracts;
using Umbrine.Hosting.Email;

namespace Umbrine.IntegrationTests;

public sealed class EmailAdapterTests
{
    [Fact]
    public async Task AdapterDoesNotExposeRecipientOrTokenWhenMessageConstructionFails()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Email:SmtpHost"] = "127.0.0.1",
                ["Email:SmtpPort"] = "1",
                ["Email:FromAddress"] = "invitations@example.test",
                ["Email:PublicOrigin"] = "https://portal.example.test",
            }
        );
        builder.AddInvitationEmail();
        await using var services = builder.Services.BuildServiceProvider();
        var token = Guid.NewGuid().ToString("N");
        var error = await Assert.ThrowsAnyAsync<Exception>(() =>
            services
                .GetRequiredService<IInvitationEmailSender>()
                .SendAsync(
                    Guid.NewGuid(),
                    new InvitationEmail(
                        "private-recipient <",
                        "Private organization",
                        token,
                        DateTimeOffset.UtcNow.AddDays(7)
                    ),
                    TestContext.Current.CancellationToken
                )
        );
        Assert.Equal("InvitationEmailDeliveryException", error.GetType().Name);
        Assert.DoesNotContain("private-recipient", error.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(token, error.ToString(), StringComparison.Ordinal);
        Assert.Null(error.InnerException);
    }
}
