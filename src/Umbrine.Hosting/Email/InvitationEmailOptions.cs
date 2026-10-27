namespace Umbrine.Hosting.Email;

internal sealed class InvitationEmailOptions
{
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public bool RequireStartTls { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "";
    public string PublicOrigin { get; set; } = "";
}
