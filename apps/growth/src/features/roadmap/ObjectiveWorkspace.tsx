import { ContextHelp } from '@umbrine/app-shell/help';
import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { SkillReference } from './SkillMapping';
import { RoadmapHistory } from './RoadmapHistory';
import type { Objective } from './api';
import { ProgressEntries } from './ProgressEntries';
import { SkillMapping } from './SkillMapping';
import { Button } from '@umbrine/ui/components/button';
import { Trash2Icon } from 'lucide-react';
import type { Baseline, ObjectiveContent } from './api';
import { SavedValue } from '@umbrine/growth-objective-work';
import { ObjectiveFeedback } from '../objective-reviews/ObjectiveFeedback';
import { ObjectiveAssessment } from '../objective-reviews/ObjectiveAssessment';

type Props = {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  reviewActionsDisabled?: boolean;
  readOnly?: boolean;
} & (
  | {
      sharedPersonSlug?: string;
      assignedObjectiveSlug?: never;
      details?: never;
      editing?: never;
      progressActions?: never;
    }
  | {
      assignedObjectiveSlug: string;
      sharedPersonSlug?: never;
      details?: never;
      editing?: never;
      progressActions?: never;
    }
  | {
      sharedPersonSlug?: never;
      assignedObjectiveSlug?: never;
      details: ReactNode;
      progressActions?: ReactNode;
      editing?: { baselines: Baseline[]; onChange: (content: ObjectiveContent) => void };
    }
);

export function ObjectiveWorkspace({
  organizationSlug,
  sharedPersonSlug,
  assignedObjectiveSlug,
  details,
  progressActions,
  editing,
  userId,
  objective,
  reviewActionsDisabled,
  readOnly,
}: Props) {
  const { t } = useTranslation('roadmap');
  const { t: reviewText } = useTranslation('objectiveReviews');
  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-2">
        <Badge variant="secondary">
          {objective.pendingCancellationId
            ? reviewText(($) => $.CancellationPending)
            : t(($) => $[objective.state])}
        </Badge>
        <ContextHelp
          label={reviewText(($) => $.assessment)}
          article="growth/objective-review"
          section="agreement"
        />
      </div>
      <ObjectiveFeedback
        organizationSlug={organizationSlug}
        userId={userId}
        objectiveSlug={objective.slug}
        scope={
          assignedObjectiveSlug
            ? { kind: 'assigned' }
            : sharedPersonSlug
              ? { kind: 'shared', personSlug: sharedPersonSlug }
              : { kind: 'own' }
        }
      />
      <RecordTabs
        label={objective.content.title || t(($) => $.untitled)}
        keepMounted
        items={[
          {
            value: 'details',
            label: t(($) => $.objectiveDetails),
            content: details ?? (
              <dl className="space-y-5">
                <SavedValue label={t(($) => $.objectiveTitle)} value={objective.content.title} />
                <SavedValue label={t(($) => $.activities)} value={objective.content.activities} />
                <SavedValue
                  label={t(($) => $.expectations)}
                  value={objective.content.evidenceExpectations}
                />
                <SavedValue label={t(($) => $.dueOn)} value={objective.content.dueOn} />
                {objective.completionDescription && (
                  <SavedValue
                    label={t(($) => $.completeDescription)}
                    value={objective.completionDescription}
                  />
                )}
                {objective.cancellationReason && (
                  <SavedValue
                    label={t(($) => $.cancellationReason)}
                    value={objective.cancellationReason}
                  />
                )}
              </dl>
            ),
          },
          {
            value: 'requirements',
            label: t(($) => $.requirementsTab),
            count: objective.content.requirements.length,
            content: (
              <div className="space-y-3">
                {!objective.content.requirements.length && (
                  <p>{t(($) => (editing ? $.noRequirements : $.noLinkedRequirements))}</p>
                )}
                {objective.content.requirements.map((requirement, index) => (
                  <div
                    key={`${requirement.skillSlug}:${requirement.revision}:${requirement.levelKey}:${requirement.pointKey ?? ''}`}
                    className="space-y-2"
                  >
                    <SkillReference
                      organizationSlug={organizationSlug}
                      sharedPersonSlug={sharedPersonSlug}
                      assignedObjectiveSlug={assignedObjectiveSlug}
                      requirement={requirement}
                    />
                    {editing && (
                      <Button
                        variant="outline"
                        onClick={() =>
                          editing.onChange({
                            ...objective.content,
                            requirements: objective.content.requirements.filter(
                              (_, position) => position !== index,
                            ),
                          })
                        }
                      >
                        <Trash2Icon aria-hidden="true" />
                        {t(($) => $.removeRequirement)}
                      </Button>
                    )}
                  </div>
                ))}
                {editing && objective.content.requirements.length < 100 && (
                  <SkillMapping
                    organizationSlug={organizationSlug}
                    points
                    baselines={editing.baselines}
                    existing={objective.content.requirements}
                    actionLabel={t(($) => $.linkRequirement)}
                    onSelect={(requirement) =>
                      editing.onChange({
                        ...objective.content,
                        requirements: [...objective.content.requirements, requirement],
                      })
                    }
                  />
                )}
              </div>
            ),
          },
          {
            value: 'progress',
            label: t(($) => $.progressTab),
            count: objective.content.progress.length,
            content: (
              <div className="space-y-5">
                <ProgressEntries
                  entries={objective.content.progress}
                  editable={!!editing}
                  onChange={
                    editing
                      ? (progress) => editing.onChange({ ...objective.content, progress })
                      : undefined
                  }
                />
                {progressActions}
              </div>
            ),
          },
          {
            value: 'assessment',
            label: reviewText(($) => $.assessment),
            content: (
              <ObjectiveAssessment
                organizationSlug={organizationSlug}
                userId={userId}
                objective={objective}
                scope={
                  assignedObjectiveSlug
                    ? { kind: 'assigned' }
                    : sharedPersonSlug
                      ? { kind: 'shared', personSlug: sharedPersonSlug }
                      : { kind: 'own' }
                }
                disabled={reviewActionsDisabled}
                readOnly={readOnly}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $.historyTab),
            content: (
              <RoadmapHistory
                organizationSlug={organizationSlug}
                sharedPersonSlug={sharedPersonSlug}
                assignedObjectiveSlug={assignedObjectiveSlug}
                objectiveSlug={objective.slug}
                userId={userId}
              />
            ),
          },
        ]}
      />
    </div>
  );
}
