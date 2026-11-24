import { useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  currentUnitLead,
  type StructureDefinition,
  type StructureWorkspace,
  type UnitLeadAssignment,
} from './api';
import { UnitLeadEditor, type UnitLeadAction } from './UnitLeadEditor';

function statusKey(lead: UnitLeadAssignment, today: string) {
  if (lead.cancelledAt) return 'structure.leadCancelled';
  if (lead.startsOn > today) return 'structure.leadScheduled';
  return currentUnitLead(lead, today) ? 'structure.leadCurrent' : 'structure.leadEnded';
}

export function UnitLeadPanel({
  organizationSlug,
  unit,
  workspace,
  canAssign,
  accept,
}: {
  organizationSlug: string;
  unit: StructureDefinition;
  workspace: StructureWorkspace;
  canAssign: boolean;
  accept: (workspace: StructureWorkspace) => Promise<void>;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const [action, setAction] = useState<UnitLeadAction>();
  const [saved, setSaved] = useState(false);
  const { today, version } = workspace;
  const assignments = workspace.unitLeads.filter((lead) => lead.unitId === unit.id);
  const current = assignments.find((lead) => currentUnitLead(lead, today));
  const upcoming = assignments
    .filter((lead) => !lead.cancelledAt && lead.startsOn > today)
    .reverse();
  const history = assignments.filter(
    (lead) => lead.cancelledAt || (lead.endsOn && lead.endsOn < today),
  );
  const ordered = [...(current ? [current] : []), ...upcoming, ...history];
  const titles = [
    ...new Set(workspace.unitLeads.flatMap((lead) => (lead.title ? [lead.title] : []))),
  ].sort((a, b) => a.localeCompare(b, locale));
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDay = (value: string) => dates.format(new Date(`${value}T00:00:00Z`));
  const editable = canAssign && !unit.archivedAt;

  function start(next: UnitLeadAction) {
    setSaved(false);
    setAction(next);
  }

  return (
    <section aria-label={t(($) => $['structure.unitLeads'])} className="grid gap-4">
      {(!current || (editable && !action)) && (
        <div className="flex flex-wrap items-center justify-between gap-2">
          {!current && <Badge variant="outline">{t(($) => $['structure.vacant'])}</Badge>}
          {editable && !action && (
            <Button className="ms-auto" onClick={() => start({ kind: 'schedule', version })}>
              {t(($) => $['structure.addLead'])}
            </Button>
          )}
        </div>
      )}
      {saved && <SaveStatus state="saved" label={t(($) => $['structure.leadSaved'])} />}
      {editable && action && (
        <UnitLeadEditor
          action={action}
          organizationSlug={organizationSlug}
          unitId={unit.id}
          today={today}
          titles={titles}
          formatDay={formatDay}
          onClose={() => setAction(undefined)}
          onSaved={async (next) => {
            await accept(next);
            setAction(undefined);
            setSaved(true);
          }}
        />
      )}
      {ordered.length > 0 && (
        <ul className="m-0 grid list-none gap-2 p-0">
          {ordered.map((lead) => (
            <li key={lead.id} className="grid gap-2 rounded-lg border p-3">
              <div className="flex min-w-0 flex-wrap items-start justify-between gap-2">
                <div className="min-w-0 wrap-anywhere">
                  <div className="font-medium">{lead.personName}</div>
                  {lead.title && <div className="text-sm text-muted-foreground">{lead.title}</div>}
                </div>
                <Badge variant={lead.id === current?.id ? 'default' : 'secondary'}>
                  {t(($) => $[statusKey(lead, today)])}
                </Badge>
              </div>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="text-sm text-muted-foreground">
                  {lead.endsOn
                    ? t(($) => $['structure.leadPeriod'], {
                        starts: formatDay(lead.startsOn),
                        ends: formatDay(lead.endsOn),
                      })
                    : t(($) => $['structure.leadOpenPeriod'], { starts: formatDay(lead.startsOn) })}
                </div>
                {editable && !action && !lead.cancelledAt && (
                  <div className="flex flex-wrap gap-2">
                    {lead.id === current?.id && lead.endsOn !== today && (
                      <Button
                        variant="outline"
                        size="sm"
                        onClick={() => start({ kind: 'end', version, lead })}
                      >
                        {t(($) => $['structure.editLeadEnd'])}
                      </Button>
                    )}
                    {lead.startsOn >= today && (
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => start({ kind: 'cancel', version, lead })}
                      >
                        {t(($) => $['structure.cancelLead'])}
                      </Button>
                    )}
                  </div>
                )}
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
