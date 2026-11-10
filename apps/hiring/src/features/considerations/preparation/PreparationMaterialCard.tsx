import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { ArrowDownIcon, ArrowUpIcon, Trash2Icon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { MinutesField } from '@umbrine/ui/components/minutes-field';
import type { InterviewPreparation, PreparedSection, PreparationMaterial } from './api';

type SelectedMaterial = PreparedSection['selection']['materials'][number];

export function PreparationMaterialCard({
  organizationSlug,
  item,
  content,
  participants,
  index,
  editable,
  onChange,
  onRemove,
}: {
  organizationSlug: string;
  item: SelectedMaterial;
  content: PreparationMaterial | undefined;
  participants: InterviewPreparation['pool']['members'];
  index: number;
  editable: boolean;
  onChange: (next: SelectedMaterial) => void;
  onRemove: () => void;
}) {
  const { t } = useTranslation('hiring');
  const name = content?.name ?? item.slug;
  return (
    <div
      role="group"
      aria-label={t(($) => $['interviewPreparation.materialGroup'], { name })}
      className="grid min-w-0 gap-4 rounded-lg border border-border p-4"
    >
      <div className="flex min-w-0 items-start justify-between gap-3">
        <div className="grid min-w-0 gap-1">
          <Link
            className="wrap-break-word text-sm font-medium underline"
            to="/organizations/$organizationSlug/interview-content/$itemSlug/revisions/$revisionNumber"
            params={{
              organizationSlug,
              itemSlug: item.slug,
              revisionNumber: String(item.revision),
            }}
          >
            {index + 1}. {name}
          </Link>
          <span className="text-xs text-muted-foreground">
            {participants.find((person) => person.personId === item.personId)?.displayName ??
              t(($) => $['interviewPreparation.unavailable'])}
            {' · '}
            {content?.estimatedMinutes == null
              ? t(($) => $['interviewPreparation.unknown'])
              : t(($) => $['interviewPreparation.budget'], { minutes: content.estimatedMinutes })}
            {content?.technologyContext && ` · ${content.technologyContext}`}
          </span>
        </div>
        {editable && (
          <Button
            variant="ghost"
            size="icon-sm"
            aria-label={t(($) => $['interviewPreparation.removeMaterial'], { name })}
            onClick={onRemove}
          >
            <Trash2Icon aria-hidden="true" />
          </Button>
        )}
      </div>
      <TextField
        label={t(($) => $['interviewPreparation.rationale'])}
        description={t(($) => $['interviewPreparation.rationaleHelp'])}
        rows={2}
        value={item.rationale ?? ''}
        maxLength={4000}
        disabled={!editable}
        onChange={(rationale) => onChange({ ...item, rationale })}
      />
      <TextField
        label={t(($) => $['interviewPreparation.discussionGuide'])}
        description={t(($) => $['interviewPreparation.discussionGuideHelp'])}
        rows={3}
        value={item.discussionGuide ?? ''}
        maxLength={8000}
        disabled={!editable}
        onChange={(discussionGuide) => onChange({ ...item, discussionGuide })}
      />
      <MinutesField
        label={t(($) => $['interviewPreparation.plannedMinutes'])}
        description={t(($) => $['interviewPreparation.plannedMinutesHelp'])}
        value={item.plannedMinutes}
        disabled={!editable}
        onChange={(plannedMinutes) => onChange({ ...item, plannedMinutes })}
      />
      {editable && (
        <Button
          variant="outline"
          size="sm"
          className="justify-self-start"
          onClick={() => onChange({ ...item, isBackup: !item.isBackup })}
        >
          {item.isBackup ? (
            <ArrowUpIcon aria-hidden="true" />
          ) : (
            <ArrowDownIcon aria-hidden="true" />
          )}
          {t(
            ($) =>
              $[
                item.isBackup
                  ? 'interviewPreparation.moveToPlan'
                  : 'interviewPreparation.moveToBackup'
              ],
          )}
        </Button>
      )}
    </div>
  );
}
