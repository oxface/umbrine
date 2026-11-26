import { useState } from 'react';
import { PlusIcon } from 'lucide-react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { affiliationsApi } from './api';
import { AffiliationEditor, type AffiliationAction } from './AffiliationEditor';
import { AffiliationTimeline } from './AffiliationTimeline';

export function PersonAffiliations({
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
  const queryKey = ['person-affiliations', user.id, organizationSlug, personSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => affiliationsApi.read({ organizationSlug, personSlug }),
    enabled: recorded,
    meta: { errorDisplay: 'inline' },
  });
  const [action, setAction] = useState<AffiliationAction>();
  const [saved, setSaved] = useState(false);
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDay = (value: string) => dates.format(new Date(`${value}T00:00:00Z`));
  if (!recorded)
    return <p className="text-sm text-muted-foreground">{t(($) => $['affiliations.draft'])}</p>;

  function edit(next: AffiliationAction) {
    setSaved(false);
    setAction(next);
  }

  return (
    <QueryContent state={query} loading={t(($) => $['affiliations.loading'])}>
      {(workspace) => (
        <Card size="sm">
          <CardContent className="grid gap-3">
            {canManage && (
              <CollectionToolbar className="justify-end">
                <Button onClick={() => edit({ kind: 'record', version: workspace.version })}>
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $['affiliations.record'])}
                </Button>
              </CollectionToolbar>
            )}
            {saved && <SaveStatus state="saved" label={t(($) => $['affiliations.saved'])} />}
            {workspace.periods.length ? (
              <AffiliationTimeline
                workspace={workspace}
                formatDay={formatDay}
                onAction={canManage ? edit : undefined}
              />
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['affiliations.empty'])}
              </p>
            )}
            {canManage && action && (
              <AffiliationEditor
                organizationSlug={organizationSlug}
                personSlug={personSlug}
                workspace={workspace}
                action={action}
                formatDay={formatDay}
                onClose={() => setAction(undefined)}
                onSaved={async (next) => {
                  await client.cancelQueries({ queryKey });
                  client.setQueryData(queryKey, next);
                  setAction(undefined);
                  setSaved(true);
                  await client.invalidateQueries({
                    queryKey: ['person-history', user.id, organizationSlug, personSlug],
                  });
                }}
              />
            )}
          </CardContent>
        </Card>
      )}
    </QueryContent>
  );
}
