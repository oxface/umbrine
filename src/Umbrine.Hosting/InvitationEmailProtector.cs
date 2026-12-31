using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting;

internal sealed class InvitationEmailProtector(
    [FromKeyedServices(InvitationProtection.Name)] IDataProtectionProvider provider
) : IInvitationEmailProtector
{
    private readonly IDataProtector protector = provider.CreateProtector(
        "Umbrine.Access.InvitationEmail.v1"
    );

    public string Protect(InvitationEmail email) =>
        protector.Protect(JsonSerializer.Serialize(email));

    public InvitationEmail Unprotect(string ciphertext) =>
        JsonSerializer.Deserialize<InvitationEmail>(protector.Unprotect(ciphertext))
        ?? throw new InvalidOperationException("Invalid protected invitation email.");
}
