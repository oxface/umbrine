import { useTranslation, type TFunction } from '@umbrine/i18n';
import type { components } from '@umbrine/api-client/schema';
import { AuditHistory, type AuditEventPresentation } from '@umbrine/ui/components/audit-history';
import { useAccount } from '@umbrine/auth';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api';

type Entry = components['schemas']['PersonHistoryEntry'];
function event(entry: Entry, t: TFunction<'personnel'>): AuditEventPresentation {
  const detail = entry.details;
  if (detail.kind === 'person.reporting-line-changed.v1') {
    const period = detail.after;
    const title = period.cancelledAt
      ? 'reportingLines.historyCancelled'
      : detail.before
        ? 'reportingLines.historyEnded'
        : detail.relatedBefore
          ? 'reportingLines.historyHandover'
          : 'reportingLines.historyRecorded';
    const describe = (item: typeof period) =>
      t(($) => $['affiliations.historyPeriod'], {
        name: item.manager.displayName,
        first: item.startsOn,
        last: item.endsOn ?? t(($) => $['affiliations.open']),
      });
    return {
      title: t(($) => $[title]),
      details: (
        <div className="grid gap-1">
          <div>{describe(period)}</div>
          {detail.relatedAfter && <div>{describe(detail.relatedAfter)}</div>}
        </div>
      ),
    };
  }
  if (detail.kind === 'person.affiliation-changed.v1')
    return {
      title: t(
        ($) =>
          $[
            detail.after.cancelledAt
              ? 'affiliations.historyCancelled'
              : detail.before
                ? 'affiliations.historyEnded'
                : detail.relatedBefore
                  ? 'affiliations.historyTransferred'
                  : 'affiliations.historyRecorded'
          ],
      ),
      details: detail.after.endsOn
        ? t(($) => $['affiliations.historyPeriod'], {
            name: detail.definitionName,
            first: detail.after.startsOn,
            last: detail.after.endsOn,
          })
        : t(($) => $['affiliations.historyFrom'], {
            name: detail.definitionName,
            date: detail.after.startsOn,
          }),
    };
  if (detail.kind === 'person.role-assignment-changed.v1')
    return {
      title: t(($) => (entry.action === 'person.role-ended' ? $['roles.end'] : $['roles.assign'])),
      details: (
        <div className="space-y-2">
          <p>
            {detail.assignment.profile.name} · {detail.assignment.startsOn} —{' '}
            {detail.assignment.endsOn ?? '—'}
          </p>
          <p>{detail.reason}</p>
        </div>
      ),
    };
  if (detail.kind === 'person.responsible-hr-changed.v1')
    return {
      title: t(
        ($) => $[detail.isAssigned ? 'personHistory.hrAssigned' : 'personHistory.hrRemoved'],
      ),
      details:
        detail.displayName ?? t(($) => $['personHistory.accountReference'], { id: detail.userId }),
    };
  if (detail.kind === 'person.account-linked.v1' || detail.kind === 'person.account-unlinked.v1')
    return {
      title: t(
        ($) =>
          $[
            detail.kind === 'person.account-linked.v1'
              ? 'personHistory.accountLinked'
              : 'personHistory.accountUnlinked'
          ],
      ),
      details: (
        <div className="space-y-1">
          <div>
            {detail.displayName ??
              t(($) => $['personHistory.accountReference'], { id: detail.userId })}
          </div>
          <div className="break-all text-xs text-muted-foreground">{detail.userId}</div>
          {'reason' in detail && <div>{detail.reason}</div>}
        </div>
      ),
    };
  if (detail.kind === 'employment.confirmed-hire-recorded.v1')
    return {
      title: t(($) => $['personHistory.employmentRecorded']),
      details: t(($) => $['personHistory.employmentStart'], { date: detail.startOn }),
    };
  if (detail.kind === 'employment.existing-recorded.v1') {
    const source = detail.source;
    return {
      title: t(($) => $['personHistory.existingEmploymentRecorded']),
      details: (
        <div className="grid gap-1">
          <div>{t(($) => $['personHistory.employmentStart'], { date: detail.startOn })}</div>
          {source && <div>{t(($) => $[`employment.source.${source}`])}</div>}
        </div>
      ),
    };
  }
  if (
    detail.kind === 'employment.correction-proposed.v1' ||
    detail.kind === 'employment.correction-applied.v1'
  ) {
    const proposed = 'proposed' in detail ? detail : null;
    const after = 'applied' in detail ? detail.applied : detail.proposed;
    const describe = ({ startOn, source }: typeof after) =>
      source
        ? t(($) => $['employment.correction.facts'], {
            start: startOn,
            source: t(($) => $[`employment.source.${source}`]),
          })
        : startOn;
    return {
      title: proposed
        ? t(($) => $['employment.correction.historyProposed'])
        : t(($) => $['employment.correction.historyApplied']),
      details: (
        <dl className="m-0 grid gap-2">
          <div>
            <dt>{t(($) => $['employment.correction.before'])}</dt>
            <dd className="m-0">{describe(detail.before)}</dd>
          </div>
          <div>
            <dt>
              {proposed
                ? t(($) => $['employment.correction.proposed'])
                : t(($) => $['employment.correction.applied'])}
            </dt>
            <dd className="m-0">{describe(after)}</dd>
          </div>
          {proposed?.evidenceReference && (
            <div>
              <dt>{t(($) => $['employment.correction.evidence'])}</dt>
              <dd className="m-0 break-words">{proposed.evidenceReference}</dd>
            </div>
          )}
          {proposed?.reason && (
            <div>
              <dt>{t(($) => $['employment.correction.reason'])}</dt>
              <dd className="m-0 whitespace-pre-wrap break-words">{proposed.reason}</dd>
            </div>
          )}
        </dl>
      ),
    };
  }
  if (detail.kind === 'employment.correction-withdrawn.v1')
    return { title: t(($) => $['employment.correction.historyWithdrawn']) };
  if (detail.kind === 'employment.date-changed.v1')
    return {
      title: t(
        ($) =>
          $[
            detail.isJoiningDate
              ? 'personHistory.joiningDateChanged'
              : 'personHistory.endDateChanged'
          ],
      ),
      details: t(($) => $['checklistDates.moved'], {
        before: detail.previousDate,
        after: detail.newDate,
      }),
    };
  if (detail.kind === 'employment.end-recorded.v1') {
    const departureReason = detail.departureReason;
    return {
      title: t(($) => $['employment.endRecorded']),
      details: (
        <div className="grid gap-1">
          <div>{t(($) => $['employment.historyEnd'], { date: detail.endOn })}</div>
          {departureReason && <div>{t(($) => $[`employment.departure.${departureReason}`])}</div>}
          {detail.reason && <div>{detail.reason}</div>}
        </div>
      ),
    };
  }
  if (
    detail.kind === 'person.affiliation-imported.v1' ||
    detail.kind === 'person.manager-imported.v1'
  ) {
    const period = detail.change.after;
    const name =
      'definitionName' in detail.change
        ? detail.change.definitionName
        : detail.change.after.manager.displayName;
    return {
      title: t(
        ($) =>
          $[
            detail.kind === 'person.affiliation-imported.v1'
              ? 'personHistory.affiliationImported'
              : 'personHistory.managerImported'
          ],
      ),
      details: (
        <div className="space-y-1">
          <div>
            {period.endsOn
              ? t(($) => $['affiliations.historyPeriod'], {
                  name,
                  first: period.startsOn,
                  last: period.endsOn,
                })
              : t(($) => $['affiliations.historyFrom'], { name, date: period.startsOn })}
          </div>
          <div>{t(($) => $['personHistory.importSourceKey'], { sourceKey: detail.sourceKey })}</div>
        </div>
      ),
    };
  }
  if (detail.kind === 'person.profile-imported.v1') {
    return {
      title: t(($) => $['personHistory.person.profile-imported.v1']),
      details: (
        <div className="space-y-1">
          <div>{detail.after.displayName}</div>
          {detail.after.contactEmail && <div>{detail.after.contactEmail}</div>}
          <div>{t(($) => $['personHistory.importSourceKey'], { sourceKey: detail.sourceKey })}</div>
        </div>
      ),
    };
  }
  const titles: Record<string, string> = {
    'person.created.v1': t(($) => $['personHistory.person.created.v1']),
    'person.draft-saved.v1': t(($) => $['personHistory.person.draft-saved.v1']),
    'person.profile-applied.v1': t(($) => $['personHistory.person.profile-applied.v1']),
  };
  const title = titles[detail.kind ?? 'unknown'];
  if (!title || !('draft' in detail || 'profile' in detail))
    return {
      title: t(($) => $['personHistory.unknown'], { action: entry.action }),
      details: t(($) => $['personHistory.detailsUnavailable'], { version: entry.schemaVersion }),
    };
  const profile = 'draft' in detail ? detail.draft : detail.profile;
  return {
    title,
    details: (
      <div className="space-y-1">
        <div>{profile.displayName || t(($) => $['personHistory.untitledDraft'])}</div>
        {profile.contactEmail && <div>{profile.contactEmail}</div>}
      </div>
    ),
  };
}
export function PersonHistory({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const history = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['person-history', user.id, organizationSlug, personSlug],
    queryFn: () => api.history(organizationSlug, personSlug),
  });

  return (
    <AuditHistory
      title={t(($) => $['personHistory.personHistory'])}
      entries={history.data}
      pending={history.isPending}
      error={history.error}
      renderEvent={(entry) => event(entry, t)}
      actorName={(id) => (id === user.id ? user.displayName : undefined)}
    />
  );
}
