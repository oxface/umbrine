import { useTranslation } from '@umbrine/i18n';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { InterviewerExpertiseForm } from './InterviewerExpertiseForm';
import { InterviewerExpertiseHistory } from './InterviewerExpertiseHistory';
import type { InterviewerExpertise } from './api';

export function InterviewerExpertiseWorkspace({
  organizationSlug,
  profile,
  editable,
  onSaved,
}: {
  organizationSlug: string;
  profile: InterviewerExpertise;
  editable: boolean;
  onSaved: () => void;
}) {
  const { t } = useTranslation('hiring');
  return (
    <RecordTabs
      label={t(($) => $['expertise.title'])}
      keepMounted
      items={[
        {
          value: 'expertise',
          label: t(($) => $['expertise.title']),
          content: (
            <InterviewerExpertiseForm
              organizationSlug={organizationSlug}
              profile={profile}
              editable={editable && profile.isAvailable}
              onSaved={onSaved}
            />
          ),
        },
        {
          value: 'history',
          label: t(($) => $['history']),
          content: (
            <InterviewerExpertiseHistory
              organizationSlug={organizationSlug}
              personSlug={profile.personSlug}
            />
          ),
        },
      ]}
    />
  );
}
