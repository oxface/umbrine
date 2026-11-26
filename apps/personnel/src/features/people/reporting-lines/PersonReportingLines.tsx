import { useState } from 'react';
import { PlusIcon } from 'lucide-react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { reportingLinesApi } from './api';
import { ReportingLineEditor, type ReportingLineAction } from './ReportingLineEditor';
import { ReportingLineTimeline } from './ReportingLineTimeline';
import { ReportingPersonLink } from './ReportingPersonLink';

export function PersonReportingLines({
  organizationSlug,
  personSlug,
  recorded,
  canManage,
}: {
  organizationSlug: string;
  personSlug: string;
  recorded: boolean;
  canManage: boolean;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const { user } = useAccount();
  const client = useQueryClient();
  const scope = ['person-reporting-lines', user.id, organizationSlug];
  const queryKey = [...scope, personSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => reportingLinesApi.read({ organizationSlug, personSlug }),
    enabled: recorded,
    meta: { errorDisplay: 'inline' },
  });
  const [action, setAction] = useState<ReportingLineAction>();
  const [saved, setSaved] = useState(false);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDay = (value: string) => dates.format(new Date(`${value}T00:00:00Z`));
  if (!recorded)
    return <p className="text-sm text-muted-foreground">{t(($) => $['reportingLines.draft'])}</p>;

  function edit(next: ReportingLineAction) {
    setSaved(false);
    setAction(next);
  }

  return (
    <QueryContent state={query} loading={t(($) => $['reportingLines.loading'])}>
      {(workspace) => (
        <div className="grid min-w-0 gap-4">
          <Card size="sm">
            <CardContent className="grid min-w-0 gap-3">
              {canManage && (
                <CollectionToolbar className="justify-end">
                  {saved && (
                    <SaveStatus state="saved" label={t(($) => $['reportingLines.saved'])} />
                  )}
                  <Button onClick={() => edit({ kind: 'record', version: workspace.version })}>
                    <PlusIcon aria-hidden="true" />
                    {t(($) => $['reportingLines.record'])}
                  </Button>
                </CollectionToolbar>
              )}
              {workspace.periods.length > 0 ? (
                <ReportingLineTimeline
                  organizationSlug={organizationSlug}
                  workspace={workspace}
                  formatDay={formatDay}
                  onAction={canManage ? edit : undefined}
                />
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['reportingLines.empty'])}
                </p>
              )}
            </CardContent>
          </Card>
          <Card size="sm" role="region" aria-label={t(($) => $['reportingLines.directReports'])}>
            <CardHeader>
              <h2 className="m-0 text-base font-semibold">
                {t(($) => $['reportingLines.directReports'])}
              </h2>
            </CardHeader>
            <CardContent>
              {workspace.directReports.length > 0 ? (
                <ul className="m-0 grid gap-2 p-0">
                  {workspace.directReports.map((person) => (
                    <li key={person.id}>
                      <ReportingPersonLink organizationSlug={organizationSlug} person={person} />
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['reportingLines.noDirectReports'])}
                </p>
              )}
            </CardContent>
          </Card>
          {canManage && action && (
            <ReportingLineEditor
              organizationSlug={organizationSlug}
              personSlug={personSlug}
              workspace={workspace}
              action={action}
              formatDay={formatDay}
              onClose={() => setAction(undefined)}
              onConflict={() => client.invalidateQueries({ queryKey })}
              onSaved={async (next) => {
                await client.cancelQueries({ queryKey });
                await client.invalidateQueries({ queryKey: scope, refetchType: 'none' });
                client.setQueryData(queryKey, next);
                setAction(undefined);
                setSaved(true);
                await client.invalidateQueries({
                  queryKey: ['person-history', user.id, organizationSlug, personSlug],
                });
              }}
            />
          )}
        </div>
      )}
    </QueryContent>
  );
}
