import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import type { Assessment, Participant, SkillResult } from './api';
import { HistoricalSkillEditor } from './HistoricalSkillEditor';

export function HistoricalSkills({
  skills,
  participants,
  comparisons,
  editable,
  onChange,
  selectedSkill,
  onSelectSkill,
}: {
  selectedSkill?: string;
  onSelectSkill?: (key?: string) => void;
  skills: SkillResult[];
  participants: Participant[];
  comparisons: Assessment['comparisons'];
  editable: boolean;
  onChange: (value: SkillResult[]) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const [localSelected, setLocalSelected] = useState<string>();
  const selected = onSelectSkill ? selectedSkill : localSelected;
  const setSelected = onSelectSkill ?? setLocalSelected;
  const skill = skills.find((item) => item.key === selected);
  const columns: ColumnDef<typeof collectionTableFeatures, SkillResult>[] = [
    { id: 'skill', header: t(($) => $.skillName), accessorKey: 'skillName', enableSorting: false },
    { id: 'category', header: t(($) => $.category), accessorKey: 'category', enableSorting: false },
    {
      id: 'required',
      header: t(($) => $.required),
      accessorKey: 'requiredLevel',
      enableSorting: false,
    },
    {
      id: 'assessed',
      header: t(($) => $.assessed),
      accessorFn: (row) => row.assessedLevel ?? t(($) => $.unassessed),
      enableSorting: false,
    },
    {
      id: 'comparison',
      header: t(($) => $.comparison),
      enableSorting: false,
      cell: ({ row }) => {
        const value =
          comparisons.find((item) => item.skillKey === row.original.key)?.comparison ?? 'unknown';
        return (
          <Badge variant={value === 'below' ? 'destructive' : 'outline'}>
            {t(($) => $[value])}
          </Badge>
        );
      },
    },
    {
      id: 'contributors',
      header: t(($) => $.contributionsTab),
      accessorFn: (row) => row.contributions.length,
      enableSorting: false,
    },
    {
      id: 'experience',
      header: t(($) => $.experienceTab),
      accessorFn: (row) => row.experience.length,
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: skills,
    columns,
    getRowId: (row) => row.key,
    manualPagination: true,
  });
  return (
    <section className="min-w-0 space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0">{t(($) => $.skills)}</h2>
        {editable && skills.length < 500 && (
          <Button
            variant="outline"
            onClick={() => {
              const key = crypto.randomUUID();
              setSelected(key);
              onChange([
                ...skills,
                {
                  key,
                  skillName: '',
                  sourceLocation: '',
                  category: '',
                  requiredLevel: '',
                  assessedLevel: null,
                  rubricReference: '',
                  narrative: '',
                  previousFindings: '',
                  newEvidence: '',
                  remainingGaps: '',
                  levelOrder: [],
                  contributions: [],
                  experience: [],
                },
              ]);
            }}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addSkill)}
          </Button>
        )}
      </div>
      <p className="text-sm">{t(($) => $.comparisonHelp)}</p>
      <RecordWorkspace
        title={skill?.skillName || t(($) => $.skillName)}
        onClose={() => setSelected(undefined)}
        detail={
          skill && (
            <HistoricalSkillEditor
              key={skill.key}
              skill={skill}
              participants={participants}
              editable={editable}
              onChange={(value) =>
                onChange(skills.map((item) => (item.key === value.key ? value : item)))
              }
              onRemove={() => {
                onChange(skills.filter((item) => item.key !== skill.key));
                setSelected(undefined);
              }}
            />
          )
        }
      >
        {skills.length ? (
          <CollectionResults
            selectedRecordId={selected ?? undefined}
            table={table}
            label={t(($) => $.skills)}
            identityColumn="skill"
            recordLabel={(row) => row.skillName || t(($) => $.skillName)}
            onOpenRecord={(row) => setSelected(row.key)}
          />
        ) : (
          <Empty>
            <EmptyTitle>{t(($) => $.noSkills)}</EmptyTitle>
          </Empty>
        )}
      </RecordWorkspace>
    </section>
  );
}
