import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { AssistantWorkspace } from '@umbrine/assistant';
import { blueprintApi, type Blueprint } from './api';
import { useOpeningBlueprintEditor } from './useOpeningBlueprintEditor';
import { OpeningBlueprintDefinition } from './OpeningBlueprintDefinition';
import { OpeningBlueprintAssistant } from './OpeningBlueprintAssistant';
import { OpeningBlueprintHistory } from './OpeningBlueprintHistory';
export function OpeningBlueprintView({
  organizationSlug,
  openingSlug,
  canMaintain,
  authoringPending,
}: {
  organizationSlug: string;
  openingSlug: string;
  canMaintain: boolean;
  authoringPending: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['opening-blueprint', account.user.id, organizationSlug, openingSlug],
    queryFn: () => blueprintApi.get(organizationSlug, openingSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['blueprint.loading'])}>
      {(record) => (
        <BlueprintRecord
          key={`${organizationSlug}:${openingSlug}`}
          organizationSlug={organizationSlug}
          initial={record}
          editable={canMaintain && !authoringPending}
        />
      )}
    </QueryContent>
  );
}
function BlueprintRecord({
  organizationSlug,
  initial,
  editable,
}: {
  organizationSlug: string;
  initial: Blueprint;
  editable: boolean;
}) {
  const { t } = useTranslation('hiring');
  const editor = useOpeningBlueprintEditor(organizationSlug, initial, editable);
  const definition = <OpeningBlueprintDefinition editor={editor} />;
  return (
    <RecordTabs
      keepMounted
      label={t(($) => $['blueprint.title'])}
      items={[
        {
          value: 'plan',
          label: t(($) => $['blueprint.plan']),
          content: editable ? (
            <AssistantWorkspace
              definitionLabel={t(($) => $['blueprint.plan'])}
              definition={definition}
              assistant={
                <OpeningBlueprintAssistant organizationSlug={organizationSlug} editor={editor} />
              }
            />
          ) : (
            definition
          ),
        },
        {
          value: 'history',
          label: t(($) => $['history']),
          content: (
            <OpeningBlueprintHistory
              organizationSlug={organizationSlug}
              openingSlug={initial.openingSlug}
            />
          ),
        },
      ]}
    />
  );
}
