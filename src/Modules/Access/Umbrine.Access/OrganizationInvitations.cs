using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Messaging;
using Gloaming.Messaging.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Contracts;

namespace Umbrine.Access;

internal sealed class OrganizationInvitations(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    IActorContextAccessor actors,
    IInvitationRecipient recipient,
    IInvitationEmailProtector protector,
    IOptions<AccessWriteLimits> limits,
    TimeProvider clock
) : IOrganizationInvitations
{
    public async Task<PagedResult<InvitationSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
        var offset = page.Offset;
        var invitations = db
            .Invitations.AsNoTracking()
            .Where(x => x.OrganizationId == member.OrganizationId);
        var rows = await invitations
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(Summary).ToArray(),
            page.PageIndex,
            page.PageSize,
            await invitations.CountAsync(cancellationToken)
        );
    }

    public async Task<CreatedInvitation> CreateAsync(
        string email,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
        var normalized = NormalizeEmail(email)
            ?? throw new AccessValidationException("invitation.email.invalid");
        // A rejected create, including one over the daily limit, commits nothing.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (
            await db
                .Invitations.Unresolved()
                .AnyAsync(
                    x =>
                        x.OrganizationId == member.OrganizationId
                        && x.NormalizedEmail == normalized,
                    cancellationToken
                )
        )
            throw new AccessValidationException("invitation.already-open");

        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow();
        var invitation = new InvitationRow
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = member.OrganizationId,
            Email = email.Trim(),
            NormalizedEmail = normalized,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = now.AddDays(7),
        };
        db.Invitations.Add(invitation);
        var organizationName = await db
            .Organizations.Where(x => x.Id == member.OrganizationId)
            .Select(x => x.Name)
            .SingleAsync(cancellationToken);
        await new PostgresOutbox<AccessDbContext>(AccessDbContext.Outbox).EnqueueAsync(
            transaction.GetDbTransaction(),
            new OutgoingMessage(
                Guid.CreateVersion7(),
                InvitationEmailPublisher.Route,
                InvitationEmailPublisher.MessageName,
                1,
                JsonSerializer.SerializeToElement(
                    new InvitationEmailDeliveryV1(
                        invitation.Id,
                        protector.Protect(
                            new InvitationEmail(
                                invitation.Email,
                                SingleLine(organizationName),
                                token,
                                invitation.ExpiresAt
                            )
                        )
                    )
                ),
                tenantKey: invitation.OrganizationId.ToString("D")
            ),
            cancellationToken
        );
        Stage(
            db,
            invitation,
            new InvitationCreatedV1(invitation.Version, invitation.Id, invitation.Email)
        );
        await DailyWriteAllowance.ConsumeAsync(
            db,
            limits.Value,
            DailyWriteKind.Invitation,
            invitation.OrganizationId,
            now,
            cancellationToken
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new CreatedInvitation(Summary(invitation), token);
    }

    public async Task RevokeAsync(
        Guid invitationId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var rows = await db
            .Invitations.FromSql(
                $"SELECT * FROM access.invitations WHERE \"Id\" = {invitationId} AND \"OrganizationId\" = {member.OrganizationId} FOR UPDATE"
            )
            .ToArrayAsync(cancellationToken);
        var invitation = rows.SingleOrDefault() ?? throw new AccessDeniedException();
        if (invitation.Version != expectedVersion)
            throw new AccessConflictException();
        if (invitation.AcceptedBy is not null)
            throw new AccessValidationException("invitation.accepted");
        if (invitation.IsRevoked)
            return;

        invitation.IsRevoked = true;
        invitation.Version++;
        Stage(
            db,
            invitation,
            new InvitationRevokedV1(invitation.Version, invitation.Id, invitation.Email)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<InvitationPreview> PreviewAsync(
        string token,
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var invitation = await FindAsync(db, token, false, cancellationToken);
        RequireRecipient(invitation, user);
        await RequireOrganizationAvailableAsync(db, invitation.OrganizationId, cancellationToken);
        return await PreviewAsync(db, invitation, user, cancellationToken);
    }

    public async Task<InvitationPreview> AcceptAsync(
        string token,
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Serialize acceptance/revocation so replay cannot duplicate membership or restore access.
        var invitation = await FindAsync(db, token, true, cancellationToken);
        RequireRecipient(invitation, user);
        await RequireOrganizationAvailableAsync(db, invitation.OrganizationId, cancellationToken);
        if (invitation.AcceptedBy is not null)
            return await PreviewAsync(db, invitation, user, cancellationToken);
        if (Status(invitation) != "Pending")
            throw new AccessValidationException("invitation.closed");

        var member = await MembershipQueries.FindForUpdateAsync(
            db,
            invitation.OrganizationId,
            user,
            cancellationToken
        );
        if (member is not null && !member.IsActiveAt(clock.GetUtcNow()))
            throw new AccessValidationException("invitation.member-suspended");
        if (
            member?.ReadmittedAt >= invitation.CreatedAt
            || await IsSupersededByMembershipAsync(
                db,
                invitation,
                clock.GetUtcNow(),
                cancellationToken
            )
        )
            throw new AccessValidationException("invitation.superseded");
        if (member is null)
        {
            member = MembershipRow.InvitedMember(
                invitation.OrganizationId,
                user,
                clock.GetUtcNow()
            );
            db.Memberships.Add(member);
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                user,
                invitation.OrganizationId,
                new MembershipCreatedV1(member.Version, user, true, false, false)
            );
        }

        invitation.AcceptedBy = user;
        invitation.Version++;
        Stage(
            db,
            invitation,
            new InvitationAcceptedV1(invitation.Version, invitation.Id, invitation.Email, user)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await PreviewAsync(db, invitation, user, cancellationToken);
    }

    // A new account proving the same address cannot use an outstanding invitation from
    // the retained member's prior admission. Accepted invitations are already bound to a UserId.
    private static Task<bool> IsSupersededByMembershipAsync(
        AccessDbContext db,
        InvitationRow invitation,
        DateTimeOffset now,
        CancellationToken cancellationToken
    ) =>
        (
            from accepted in db.Invitations.AsNoTracking()
            join member in db.Memberships.AsNoTracking()
                on new { accepted.OrganizationId, UserId = accepted.AcceptedBy } equals new
                {
                    member.OrganizationId,
                    UserId = (Guid?)member.UserId,
                }
            where
                accepted.OrganizationId == invitation.OrganizationId
                && accepted.NormalizedEmail == invitation.NormalizedEmail
                && (
                    !member.IsActive
                    || member.SuspensionAt <= now
                    || member.ReadmittedAt >= invitation.CreatedAt
                )
            select member.UserId
        ).AnyAsync(cancellationToken);

    private static async Task RequireOrganizationAvailableAsync(
        AccessDbContext db,
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        if (await db.SuspendedOrganizations().ContainsAsync(organizationId, cancellationToken))
            throw new AccessDeniedException();
    }

    private static async Task<InvitationRow> FindAsync(
        AccessDbContext db,
        string token,
        bool lockRow,
        CancellationToken cancellationToken
    )
    {
        if (token is not { Length: 64 } || token.Any(c => !char.IsAsciiHexDigit(c)))
            throw new AccessDeniedException();
        var hash = Hash(token);
        if (lockRow)
        {
            var rows = await db
                .Invitations.FromSql(
                    $"SELECT * FROM access.invitations WHERE \"TokenHash\" = {hash} FOR UPDATE"
                )
                .ToArrayAsync(cancellationToken);
            return rows.SingleOrDefault() ?? throw new AccessDeniedException();
        }

        return await db
            .Invitations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken)
            ?? throw new AccessDeniedException();
    }

    // The name is tenant-written text placed inside Umbrine's plain-text instructions. Collapse
    // every whitespace or control run, including line separators, so it cannot start a new line.
    private static string SingleLine(string name)
    {
        var line = new StringBuilder(name.Length);
        var separated = false;
        foreach (var character in name)
        {
            if (char.IsWhiteSpace(character) || char.IsControl(character))
            {
                separated = line.Length > 0;
                continue;
            }

            if (separated)
                line.Append(' ');
            separated = false;
            line.Append(character);
        }

        return line.ToString();
    }

    private void RequireRecipient(InvitationRow invitation, Guid user)
    {
        if (invitation.AcceptedBy is { } accepted)
        {
            if (accepted != user)
                throw new AccessDeniedException();
            return;
        }

        if (NormalizeEmail(recipient.VerifiedEmail) != invitation.NormalizedEmail)
            throw new AccessDeniedException();
    }

    private async Task<InvitationPreview> PreviewAsync(
        AccessDbContext db,
        InvitationRow invitation,
        Guid user,
        CancellationToken cancellationToken
    )
    {
        var organization = await db
            .Organizations.AsNoTracking()
            .SingleAsync(x => x.Id == invitation.OrganizationId, cancellationToken);
        var active = await db
            .Memberships.AsNoTracking()
            .ActiveAt(clock.GetUtcNow())
            .AnyAsync(
                x => x.OrganizationId == organization.Id && x.UserId == user,
                cancellationToken
            );
        return new InvitationPreview(
            organization.Name,
            organization.Slug,
            Status(invitation),
            active
        );
    }

    private InvitationSummary Summary(InvitationRow invitation) =>
        new(
            invitation.Id,
            invitation.Email,
            Status(invitation),
            invitation.CreatedAt,
            invitation.ExpiresAt,
            invitation.AcceptedBy,
            invitation.Version
        );

    private string Status(InvitationRow invitation) =>
        invitation.AcceptedBy is not null ? "Accepted"
        : invitation.IsRevoked ? "Revoked"
        : invitation.ExpiresAt <= clock.GetUtcNow() ? "Expired"
        : "Pending";

    private void Stage(
        AccessDbContext db,
        InvitationRow invitation,
        AccessHistoryDetails details
    ) =>
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            invitation.Id,
            invitation.OrganizationId,
            details
        );

    private static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string? NormalizeEmail(string? email)
    {
        var text = email?.Trim();
        return
            text is { Length: > 0 and <= 254 }
            && MailAddress.TryCreate(text, out var address)
            && string.Equals(text, address.Address, StringComparison.OrdinalIgnoreCase)
            && address.Host.Contains('.', StringComparison.Ordinal)
            ? text.ToUpperInvariant()
            : null;
    }

    private static async Task SaveAsync(AccessDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new AccessConflictException();
        }
    }
}
