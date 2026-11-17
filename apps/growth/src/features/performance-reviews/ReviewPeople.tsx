import { ContextHelp } from '@umbrine/app-shell/help';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import type { components } from '@umbrine/api-client/schema';
import type { Preparation, ReviewPerson } from './api';
type Suggestion = components['schemas']['ReviewParticipantSuggestion'];

export function ReviewPeople({
  content,
  candidates,
  suggestions,
  employeeUserId,
  currentUserId,
  onChange,
}: {
  content: Preparation;
  candidates: ReviewPerson[];
  suggestions: Suggestion[];
  employeeUserId?: string;
  currentUserId: string;
  onChange: (value: Preparation) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const ids = new Set([
    currentUserId,
    ...content.stages.flatMap((stage) => stage.participants.map((person) => person.userId)),
    ...[content.consolidatorUserId, content.approverUserId].filter(
      (value): value is string => !!value,
    ),
    ...suggestions.map((person) => person.person.userId),
  ]);
  const rows = candidates.filter((person) => ids.has(person.userId));
  const assessmentStages = content.stages.filter(
    (stage) =>
      stage.participants.length === 0 ||
      stage.participants.some((person) => person.userId !== employeeUserId),
  );
  const add = (id: string) => {
    if (!id) return;
    const stage = assessmentStages[0];
    onChange({
      ...content,
      stages: stage
        ? content.stages.map((item) =>
            item.key === stage.key
              ? { ...item, participants: [...item.participants, { userId: id, required: true }] }
              : item,
          )
        : [
            ...content.stages,
            {
              key: crypto.randomUUID(),
              name: t(($) => $.assessors),
              participants: [{ userId: id, required: true }],
            },
          ],
    });
  };
  const columns: ColumnDef<typeof collectionTableFeatures, ReviewPerson>[] = [
    {
      id: 'person',
      header: t(($) => $.actor),
      enableSorting: false,
      cell: ({ row }) => {
        const suggestion = suggestions.find((item) => item.person.userId === row.original.userId);
        return (
          <div className="space-y-1">
            <div>{row.original.name}</div>
            {suggestion && (
              <Badge variant="outline">
                {t(($) => (suggestion.isMentor ? $.suggestedMentor : $.suggestedAssessor))}
              </Badge>
            )}
          </div>
        );
      },
    },
    ...assessmentStages.map((stage) => ({
      id: stage.key,
      header: stage.name,
      enableSorting: false,
      cell: ({ row }: { row: { original: ReviewPerson } }) => {
        const person = row.original;
        const suggestion = suggestions.find((item) => item.person.userId === person.userId);
        return (
          <Checkbox
            aria-label={`${stage.name}: ${person.name}`}
            disabled={
              person.userId === employeeUserId ||
              (suggestion?.canContribute === false &&
                !stage.participants.some((item) => item.userId === person.userId))
            }
            checked={stage.participants.some((item) => item.userId === person.userId)}
            onCheckedChange={(checked) =>
              onChange({
                ...content,
                stages: content.stages.map((item) =>
                  item.key === stage.key
                    ? {
                        ...item,
                        participants: checked
                          ? [...item.participants, { userId: person.userId, required: true }]
                          : item.participants.filter((p) => p.userId !== person.userId),
                      }
                    : item,
                ),
              })
            }
          />
        );
      },
    })),
    ...(['consolidatorUserId', 'approverUserId'] as const).map((field) => ({
      id: field,
      header: t(($) => (field === 'consolidatorUserId' ? $.consolidator : $.approver)),
      enableSorting: false,
      cell: ({ row }: { row: { original: ReviewPerson } }) => {
        const person = row.original;
        const suggestion = suggestions.find((item) => item.person.userId === person.userId);
        return (
          <Checkbox
            aria-label={`${t(($) => (field === 'consolidatorUserId' ? $.consolidator : $.approver))}: ${person.name}`}
            disabled={
              person.userId === employeeUserId ||
              !!(
                suggestion &&
                content[field] !== person.userId &&
                !(field === 'consolidatorUserId'
                  ? suggestion.canConsolidate
                  : suggestion.canApprove)
              )
            }
            checked={content[field] === person.userId}
            onCheckedChange={(checked) =>
              onChange({ ...content, [field]: checked ? person.userId : null })
            }
          />
        );
      },
    })),
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: rows,
    getRowId: (row) => row.userId,
    manualPagination: true,
    manualSorting: true,
  });
  return (
    <section className="space-y-4">
      <div className="flex items-start gap-2">
        <h2>{t(($) => $.people)}</h2>
        <ContextHelp
          article="growth/performance-reviews"
          section="profiles"
          label={t(($) => $.people)}
        />
      </div>
      <div className="overflow-hidden rounded-lg border border-border">
        <CollectionResults
          table={table}
          label={t(($) => $.people)}
          identityColumn="person"
          recordLabel={(person) => person.name}
        />
      </div>
      <FieldSelect
        label={t(($) => $.addPerson)}
        value=""
        options={[
          { value: '', label: t(($) => $.choose) },
          ...candidates
            .filter((person) => !ids.has(person.userId) && person.userId !== employeeUserId)
            .map((person) => ({ value: person.userId, label: person.name })),
        ]}
        onChange={add}
      />
    </section>
  );
}
