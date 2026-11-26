import { CalendarPlusIcon, ThermometerIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { Button } from '@umbrine/ui/components/button';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { AbsenceEditor } from './AbsenceEditor';
import { AssignedLeave } from './AssignedLeave';
import { LeaveList } from './LeaveList';
import { CancelLeave, OwnLeaveDetails, type OwnLeaveAction } from './OwnLeaveDetails';
import { ReplaceLeaveCoverer } from './ReplaceLeaveCoverer';
import type { AbsenceWorkspace } from './api';
import { useLeaveWorkspace } from './useLeaveWorkspace';

type Panel =
  | { kind: 'requestLeave' | 'reportSickness' }
  | { kind: 'own' | 'assigned' | OwnLeaveAction; id: string };
type Notice =
  | 'leaveRequested'
  | 'sicknessReported'
  | 'sicknessCorrected'
  | 'covererChanged'
  | 'leaveCancelled'
  | 'decisionSaved';

export function LeaveView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('leave');
  const query = useLeaveWorkspace(organizationSlug);

  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.title)}</h1>
        <ContextHelp article="employee/leave" label={t(($) => $.title)} />
      </div>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(workspace) => (
          <LeaveWorkspace organizationSlug={organizationSlug} workspace={workspace} />
        )}
      </QueryContent>
    </PageLayout>
  );
}

function LeaveWorkspace({
  organizationSlug,
  workspace,
}: {
  organizationSlug: string;
  workspace: AbsenceWorkspace;
}) {
  const { t } = useTranslation('leave');
  const { personSlug, today, own, assigned, participants } = workspace;
  const [tab, setTab] = useState(!personSlug && assigned.length ? 'assigned' : 'mine');
  const [panel, setPanel] = useState<Panel | null>(null);
  const [notice, setNotice] = useState<Notice>();
  const close = () => setPanel(null);
  const open = (next: Panel) => {
    setNotice(undefined);
    setPanel(next);
  };
  const saved = (result: Notice) => {
    setNotice(result);
    close();
  };
  const record = panel && 'id' in panel ? own.find((item) => item.id === panel.id) : undefined;
  const action =
    panel?.kind === 'assigned'
      ? assigned.find(({ absence }) => absence.id === panel.id)
      : undefined;

  return (
    <div className="grid gap-4">
      <RecordTabs
        label={t(($) => $.sections)}
        value={tab}
        onValueChange={setTab}
        items={[
          {
            value: 'mine',
            label: t(($) => $.myLeave),
            content: personSlug ? (
              <div className="grid gap-4">
                <CollectionToolbar>
                  <Button type="button" onClick={() => open({ kind: 'requestLeave' })}>
                    <CalendarPlusIcon aria-hidden="true" />
                    {t(($) => $.requestLeave)}
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    onClick={() => open({ kind: 'reportSickness' })}
                  >
                    <ThermometerIcon aria-hidden="true" />
                    {t(($) => $.reportSickness)}
                  </Button>
                </CollectionToolbar>
                <LeaveList
                  rows={own.map((absence) => ({ absence }))}
                  onOpen={({ absence }) => open({ kind: 'own', id: absence.id })}
                />
              </div>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noPersonnelLink)}</p>
            ),
          },
          {
            value: 'assigned',
            label: t(($) => $.assignedActions),
            count: assigned.length,
            content: (
              <LeaveList
                rows={assigned}
                assigned
                onOpen={({ absence }) => open({ kind: 'assigned', id: absence.id })}
              />
            ),
          },
        ]}
      />
      {notice && <SaveStatus state="saved" label={t(($) => $[notice])} />}
      {panel?.kind === 'assigned' && action && (
        <AssignedLeave
          key={action.absence.id}
          organizationSlug={organizationSlug}
          assigned={action}
          participants={participants}
          onClose={close}
          onSaved={() => saved('decisionSaved')}
        />
      )}
      {panel?.kind === 'own' && record && (
        <OwnLeaveDetails
          absence={record}
          participants={participants}
          today={today}
          onClose={close}
          onAction={(kind) => open({ kind, id: record.id })}
        />
      )}
      {panel?.kind === 'cancel' && record && (
        <CancelLeave
          organizationSlug={organizationSlug}
          absence={record}
          participants={participants}
          today={today}
          onClose={close}
          onSaved={() => saved('leaveCancelled')}
        />
      )}
      {panel?.kind === 'replace' && record && (
        <ReplaceLeaveCoverer
          organizationSlug={organizationSlug}
          absence={record}
          onClose={close}
          onSaved={() => saved('covererChanged')}
        />
      )}
      {panel &&
        personSlug &&
        (panel.kind === 'requestLeave' || panel.kind === 'reportSickness') && (
          <AbsenceEditor
            key={panel.kind}
            organizationSlug={organizationSlug}
            personSlug={personSlug}
            today={today}
            mode={panel.kind}
            onClose={close}
            onSaved={() =>
              saved(panel.kind === 'requestLeave' ? 'leaveRequested' : 'sicknessReported')
            }
          />
        )}
      {panel?.kind === 'correct' && personSlug && record && (
        <AbsenceEditor
          key={record.id}
          organizationSlug={organizationSlug}
          personSlug={personSlug}
          today={today}
          mode="correctSickness"
          source={record}
          onClose={close}
          onSaved={() => saved('sicknessCorrected')}
        />
      )}
      {panel &&
        (panel.kind === 'assigned'
          ? !action
          : 'id' in panel
            ? !record || !personSlug
            : !personSlug) && (
          <RecordPanel title={t(($) => $.details)} onClose={close}>
            <p className="text-sm">{t(($) => $.unavailable)}</p>
          </RecordPanel>
        )}
    </div>
  );
}
