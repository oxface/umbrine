import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Card, CardContent } from '@umbrine/ui/components/card';
import type { PlanContent, Baseline, Requirement } from './api';
import { TargetProfile } from './TargetProfile';
import { RoadmapObjectives } from './RoadmapObjectives';
import { Baselines } from './Baselines';
import { RoadmapHistory } from './RoadmapHistory';
import { SavedValue } from '@umbrine/growth-objective-work';
import { RoadmapAssessorList } from '../mentoring/AssessorList';

type PlanEditing = {
  disabled: boolean;
  onTargetChange: (target: PlanContent['targetProfile']) => void;
  onBaselinesChange: (baselines: Baseline[]) => void;
  plan: ReactNode;
  baselineAssistance?: ReactNode;
  objectivePlanning?: (requirements: Requirement[]) => ReactNode;
};
type Props = {
  organizationSlug: string;
  userId: string;
  content: PlanContent;
  roadmapId: string;
  readOnly?: boolean;
  sections?: RecordSectionControl;
  objectiveSlug?: string;
  participants: ReactNode;
  sharedPersonSlug?: string;
  editing?: PlanEditing;
};

// The workspace owns roadmap structure and presentation. Admission, autosave and business
// commands belong to its callers; shared readership never supplies editing capabilities.
export function RoadmapWorkspace({
  organizationSlug,
  userId,
  content,
  roadmapId,
  readOnly,
  sections,
  objectiveSlug,
  participants,
  sharedPersonSlug,
  editing,
}: Props) {
  const { t } = useTranslation('roadmap');
  return (
    <RecordTabs
      {...sections}
      defaultValue={objectiveSlug ? 'objectives' : 'overview'}
      label={t(($) => $.plan)}
      keepMounted
      items={[
        {
          value: 'overview',
          label: t(($) => $.overviewTab),
          content: (
            <fieldset disabled={editing?.disabled} className="min-w-0 space-y-6">
              <TargetProfile
                organizationSlug={organizationSlug}
                sharedPersonSlug={sharedPersonSlug}
                baselines={content.baselines}
                target={content.targetProfile}
                onChange={editing?.onTargetChange}
                planning={editing?.objectivePlanning}
              />
            </fieldset>
          ),
        },
        {
          value: 'objectives',
          label: t(($) => $.objectives),
          content: (
            <RoadmapObjectives
              key={roadmapId}
              roadmapId={roadmapId}
              readOnly={readOnly}
              baselines={content.baselines}
              organizationSlug={organizationSlug}
              userId={userId}
              objectiveSlug={objectiveSlug}
              sharedPersonSlug={sharedPersonSlug}
            />
          ),
        },
        {
          value: 'plan',
          label: t(($) => $.planTab),
          content: editing?.plan ?? (
            <Card>
              <CardContent className="grid gap-5 p-4 sm:p-6">
                <p className="text-sm">{t(($) => $.datesHelp)}</p>
                <dl className="grid gap-5 sm:grid-cols-2">
                  <SavedValue label={t(($) => $.startsOn)} value={content.startsOn} />
                  <SavedValue label={t(($) => $.endsOn)} value={content.endsOn} />
                  <SavedValue label={t(($) => $.nextReview)} value={content.nextReviewOn} />
                  <SavedValue label={t(($) => $.notes)} value={content.notes} />
                </dl>
              </CardContent>
            </Card>
          ),
        },
        {
          value: 'baseline',
          label: t(($) => $.baselineTab),
          count: content.baselines.length,
          content: (
            <fieldset disabled={editing?.disabled} className="min-w-0 space-y-4">
              {editing?.baselineAssistance}
              <Baselines
                organizationSlug={organizationSlug}
                sharedPersonSlug={sharedPersonSlug}
                entries={content.baselines}
                onChange={editing?.onBaselinesChange}
              />
            </fieldset>
          ),
        },
        {
          value: 'participants',
          label: t(($) => $.participants),
          content: (
            <div className="space-y-6">
              {participants}
              <RoadmapAssessorList
                organizationSlug={organizationSlug}
                userId={userId}
                roadmapId={roadmapId}
                personSlug={sharedPersonSlug}
              />
            </div>
          ),
        },
        {
          value: 'history',
          label: t(($) => $.historyTab),
          content: (
            <RoadmapHistory
              roadmapId={roadmapId}
              organizationSlug={organizationSlug}
              userId={userId}
              sharedPersonSlug={sharedPersonSlug}
            />
          ),
        },
      ]}
    />
  );
}
