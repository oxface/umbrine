import { RecordWorkspace } from '@umbrine/ui/components/record-workspace';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { ArrowUpIcon, ArrowDownIcon, PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { MinutesField } from '@umbrine/ui/components/minutes-field';
import type { OpeningBlueprintEditor } from './useOpeningBlueprintEditor';
import type { BlueprintSection } from './api';
export function OpeningBlueprintSections({
  editor,
}: {
  editor: Pick<OpeningBlueprintEditor, 'content' | 'record' | 'editable' | 'update'>;
}) {
  const { t } = useTranslation('hiring');
  const [selected, setSelected] = useState<string | null>(null);
  const sections = editor.content.sections;
  const selectedIndex = sections.findIndex((section) => section.key === selected);
  const section = sections[selectedIndex];
  const update = (next: BlueprintSection) =>
    editor.update({
      ...editor.content,
      sections: sections.map((value) => (value.key === next.key ? next : value)),
    });
  const move = (offset: number) => {
    const next = [...sections];
    [next[selectedIndex], next[selectedIndex + offset]] = [
      next[selectedIndex + offset]!,
      next[selectedIndex]!,
    ];
    editor.update({ ...editor.content, sections: next });
  };
  const timings = sectionTimings(sections);
  const columns: ColumnDef<typeof collectionTableFeatures, BlueprintSection>[] = [
    {
      id: 'title',
      header: t(($) => $['blueprint.section']),
      accessorFn: (section) => section.title || t(($) => $['blueprint.untitled']),
      enableSorting: false,
    },
    {
      id: 'responsibility',
      header: t(($) => $['blueprint.responsibility']),
      accessorFn: (section) => section.responsibility || t(($) => $['blueprint.unassigned']),
      enableSorting: false,
    },
    {
      id: 'minutes',
      header: t(($) => $['blueprint.sectionBudget']),
      accessorFn: (section) =>
        section.minutes == null
          ? t(($) => $['blueprint.unknown'])
          : t(($) => $['blueprint.minutes'], { count: Number(section.minutes) }),
      enableSorting: false,
    },
    {
      id: 'offset',
      header: t(($) => $['blueprint.offset']),
      accessorFn: (section) => {
        const time = timings.get(section.key)!;
        return time.start == null || time.end == null
          ? t(($) => $['blueprint.unknown'])
          : `${time.start}–${time.end}`;
      },
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: sections,
    columns,
    getRowId: (section) => section.key,
    // This bounded, ordered schedule shows every section without independent paging.
    manualPagination: true,
  });
  const included = editor.record.opening.source.criteria.filter(
    (criterion) =>
      !editor.record.opening.draft.requirements.some(
        (r) => r.criterionSlug === criterion.criterionSlug && r.isExcluded,
      ),
  );
  return (
    <section className="grid min-w-0 gap-4" aria-label={t(($) => $['blueprint.sections'])}>
      <div className="flex items-center justify-between gap-3">
        <h3 className="m-0 text-base font-semibold">{t(($) => $['blueprint.sections'])}</h3>
        {editor.editable && (
          <Button
            variant="outline"
            disabled={sections.length >= 50}
            onClick={() => {
              const key = crypto.randomUUID();
              editor.update({
                ...editor.content,
                sections: [
                  ...sections,
                  {
                    key,
                    title: '',
                    objective: '',
                    responsibility: '',
                    minutes: null,
                    criterionSlugs: [],
                  },
                ],
              });
              setSelected(key);
            }}
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $['blueprint.addSection'])}
          </Button>
        )}
      </div>
      <RecordWorkspace
        title={section?.title || t(($) => $['blueprint.sectionDetails'])}
        onClose={() => setSelected(null)}
        detail={
          section && (
            <section
              aria-label={t(($) => $['blueprint.sectionDetails'])}
              className="grid gap-5 rounded-lg border border-border p-4"
            >
              <div className="flex flex-wrap justify-end gap-2">
                {editor.editable && (
                  <>
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={selectedIndex === 0}
                      onClick={() => move(-1)}
                    >
                      <ArrowUpIcon aria-hidden="true" />
                      {t(($) => $['blueprint.moveUp'])}
                    </Button>
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={selectedIndex === sections.length - 1}
                      onClick={() => move(1)}
                    >
                      <ArrowDownIcon aria-hidden="true" />
                      {t(($) => $['blueprint.moveDown'])}
                    </Button>
                    <Button
                      variant="destructive"
                      size="sm"
                      onClick={() => {
                        editor.update({
                          ...editor.content,
                          sections: sections.filter((value) => value.key !== section.key),
                        });
                        setSelected(null);
                      }}
                    >
                      <Trash2Icon aria-hidden="true" />
                      {t(($) => $['blueprint.removeSection'])}
                    </Button>
                  </>
                )}
              </div>
              <TextField
                label={t(($) => $['blueprint.sectionTitle'])}
                value={section.title}
                onChange={(title) => update({ ...section, title })}
                disabled={!editor.editable}
                maxLength={200}
              />
              <TextField
                label={t(($) => $['blueprint.objective'])}
                value={section.objective}
                onChange={(objective) => update({ ...section, objective })}
                disabled={!editor.editable}
                maxLength={8000}
                rows={3}
              />
              <TextField
                label={t(($) => $['blueprint.responsibility'])}
                description={t(($) => $['blueprint.responsibilityHelp'])}
                value={section.responsibility}
                onChange={(responsibility) => update({ ...section, responsibility })}
                disabled={!editor.editable}
                maxLength={200}
              />
              <MinutesField
                label={t(($) => $['blueprint.sectionBudget'])}
                value={section.minutes}
                onChange={(minutes) => update({ ...section, minutes })}
                disabled={!editor.editable}
              />
              <fieldset className="grid gap-3">
                <legend className="mb-3 text-sm font-medium">
                  {t(($) => $['blueprint.criteria'])}
                </legend>
                {included.map((criterion) => (
                  <label key={criterion.criterionSlug} className="flex items-start gap-3 text-sm">
                    <Checkbox
                      checked={section.criterionSlugs.includes(criterion.criterionSlug)}
                      disabled={!editor.editable}
                      onCheckedChange={(checked) =>
                        update({
                          ...section,
                          criterionSlugs: checked
                            ? [...section.criterionSlugs, criterion.criterionSlug]
                            : section.criterionSlugs.filter(
                                (slug) => slug !== criterion.criterionSlug,
                              ),
                        })
                      }
                    />
                    {criterion.content.name}
                  </label>
                ))}
                {section.criterionSlugs
                  .filter((slug) => !included.some((criterion) => criterion.criterionSlug === slug))
                  .map((slug) => (
                    <label key={slug} className="flex items-start gap-3 text-sm">
                      <Checkbox
                        checked
                        disabled={!editor.editable}
                        onCheckedChange={() =>
                          update({
                            ...section,
                            criterionSlugs: section.criterionSlugs.filter(
                              (value) => value !== slug,
                            ),
                          })
                        }
                      />
                      {slug} · {t(($) => $['blueprint.unavailableCriterion'])}
                    </label>
                  ))}
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $['blueprint.criteriaHelp'])}
                </p>
              </fieldset>
            </section>
          )
        }
      >
        {' '}
        {sections.length > 0 ? (
          <CollectionResults
            selectedRecordId={selected ?? undefined}
            table={table}
            label={t(($) => $['blueprint.sections'])}
            identityColumn="title"
            recordLabel={(section) => section.title || t(($) => $['blueprint.untitled'])}
            onOpenRecord={(section) => setSelected(section.key)}
          />
        ) : (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $['blueprint.empty'])}</p>
        )}
      </RecordWorkspace>
    </section>
  );
}

function sectionTimings(sections: BlueprintSection[]) {
  let elapsed: number | null = 0;
  const timings = new Map<string, { start: number | null; end: number | null }>();
  for (const section of sections) {
    const start: number | null = elapsed;
    elapsed = start != null && section.minutes != null ? start + Number(section.minutes) : null;
    timings.set(section.key, { start, end: elapsed });
  }
  return timings;
}
