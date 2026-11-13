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
import { SavedValue } from './SavedValue';

type Props = {
  organizationSlug: string;
  userId: string;
  objective: Objective;
} & (
  | { sharedPersonSlug: string; details?: never; editing?: never }
  | {
      sharedPersonSlug?: never;
      details: ReactNode;
      editing?: { baselines: Baseline[]; onChange: (content: ObjectiveContent) => void };
    }
);

export function ObjectiveWorkspace({
  organizationSlug,
  sharedPersonSlug,
  details,
  editing,
  userId,
  objective,
}: Props) {
  const { t } = useTranslation('roadmap');
  return (
    <div className="space-y-4">
      <Badge variant="secondary">{t(($) => $[objective.state])}</Badge>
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
              <ProgressEntries
                entries={objective.content.progress}
                editable={!!editing}
                onChange={
                  editing
                    ? (progress) => editing.onChange({ ...objective.content, progress })
                    : undefined
                }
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
