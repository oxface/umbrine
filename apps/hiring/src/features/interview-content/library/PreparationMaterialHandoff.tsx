import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { preparationApi } from '../../considerations/preparation/api';
import {
  preparationMaterialSettings,
  type PreparationMaterialSettings,
} from '../batches/preparation-material-settings';
import { InterviewContentBatchAssistant } from '../batches/InterviewContentBatchAssistant';

export function PreparationMaterialHandoff({
  organizationSlug,
  criterionSlug,
  fromCase,
  sectionKey,
}: {
  organizationSlug: string;
  criterionSlug: string;
  fromCase: string;
  sectionKey: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['interview-preparation', account.user.id, organizationSlug, fromCase],
    queryFn: () => preparationApi.get(organizationSlug, fromCase),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-4">
      <QueryContent state={query} loading={t(($) => $['interviewPreparation.loading'])}>
        {(record) => (
          <HandoffAssistant
            organizationSlug={organizationSlug}
            criterionSlug={criterionSlug}
            settings={preparationMaterialSettings(record, sectionKey, criterionSlug)}
          />
        )}
      </QueryContent>
    </div>
  );
}
function HandoffAssistant({
  organizationSlug,
  criterionSlug,
  settings,
}: {
  organizationSlug: string;
  criterionSlug: string;
  settings?: PreparationMaterialSettings;
}) {
  const { t } = useTranslation('hiring');
  return settings ? (
    <InterviewContentBatchAssistant
      organizationSlug={organizationSlug}
      criterionSlug={criterionSlug}
      preparationSettings={settings}
    />
  ) : (
    <p role="status">{t(($) => $['materialHandoff.unavailable'])}</p>
  );
}
