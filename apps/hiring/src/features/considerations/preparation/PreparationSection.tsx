import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon, Trash2Icon } from 'lucide-react';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { PreparationMaterialPicker } from './PreparationMaterialPicker';
import type { PreparedSection, InterviewPreparation, PreparationMaterial } from './api';

export function PreparationSection({
  organizationSlug,
  record,
  value,
  onChange,
  editable,
}: {
  organizationSlug: string;
  record: InterviewPreparation;
  value: PreparedSection;
  onChange: (next: PreparedSection) => void;
  editable: boolean;
}) {
  const { t } = useTranslation('hiring');
  const [picking, setPicking] = useState(false);
  const [personId, setPersonId] = useState('');
  const [added, setAdded] = useState<PreparationMaterial[]>([]);
  const selectedIds = value.selection.participantIds;
  const participants = record.pool.members.filter(
    (x) => x.isActive || selectedIds.includes(x.personId),
  );
  const assignmentOptions = [
    { value: '', label: t(($) => $['interviewPreparation.chooseParticipant']) },
    ...participants
      .filter((x) => selectedIds.includes(x.personId) && x.isActive)
      .map((x) => ({ value: x.personId, label: x.displayName })),
  ];
  const material = [...record.selectedMaterials, ...added];
  return (
    <Card className="min-w-0" role="region" aria-label={value.section.title}>
      <CardHeader className="grid gap-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h3 className="m-0 text-base font-semibold">{value.section.title}</h3>
          <Badge variant="outline">
            {value.section.minutes == null
              ? t(($) => $['interviewPreparation.unknown'])
              : t(($) => $['interviewPreparation.budget'], { minutes: value.section.minutes })}
          </Badge>
        </div>
        <p className="m-0 text-sm text-muted-foreground">
          {value.section.responsibility} · {value.section.objective}
        </p>
        <div className="flex flex-wrap gap-2">
          {value.section.criterionSlugs.map((slug) => (
            <Badge key={slug} variant="secondary">
              {record.pool.coverage.find((x) => x.criterionSlug === slug)?.name ?? slug}
            </Badge>
          ))}
        </div>
      </CardHeader>
      <CardContent className="grid min-w-0 gap-5">
        <fieldset className="grid gap-3">
          <legend className="mb-3 text-sm font-medium">
            {t(($) => $['interviewPreparation.participants'])}
          </legend>
          {participants.map((person) => (
            <label key={person.personId} className="flex items-start gap-3 text-sm">
              <Checkbox
                checked={selectedIds.includes(person.personId)}
                disabled={!editable}
                onCheckedChange={(checked) => {
                  onChange({
                    ...value,
                    selection: {
                      ...value.selection,
                      participantIds: checked
                        ? [...selectedIds, person.personId]
                        : selectedIds.filter((id) => id !== person.personId),
                      materials: checked
                        ? value.selection.materials
                        : value.selection.materials.filter((x) => x.personId !== person.personId),
                    },
                  });
                  if (!checked && personId === person.personId) setPersonId('');
                }}
              />
              <span>
                {person.displayName}
                {!person.isActive && ` · ${t(($) => $['interviewPreparation.unavailable'])}`}
                <span className="mt-1 block text-xs text-muted-foreground">
                  {person.expertise.technologies.join(', ')}
                </span>
              </span>
            </label>
          ))}
          {!participants.length && (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['interviewPreparation.noParticipants'])}
            </p>
          )}
        </fieldset>
        <section
          aria-label={t(($) => $['interviewPreparation.materials'])}
          className="grid min-w-0 gap-3"
        >
          <h4 className="m-0 text-sm font-medium">
            {t(($) => $['interviewPreparation.materials'])}
          </h4>
          {value.selection.materials.map((item, index) => {
            const content = material.find(
              (x) => x.slug === item.slug && x.revision === item.revision,
            );
            return (
              <div
                key={item.slug}
                className="flex min-w-0 items-start justify-between gap-3 rounded-lg border border-border p-4"
              >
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
                    {index + 1}. {content?.name ?? item.slug}
                  </Link>
                  <span className="text-xs text-muted-foreground">
                    {participants.find((x) => x.personId === item.personId)?.displayName ??
                      t(($) => $['interviewPreparation.unavailable'])}
                    {' · '}
                    {content?.estimatedMinutes == null
                      ? t(($) => $['interviewPreparation.unknown'])
                      : t(($) => $['interviewPreparation.budget'], {
                          minutes: content.estimatedMinutes,
                        })}
                    {content?.technologyContext && ` · ${content.technologyContext}`}
                  </span>
                </div>
                {editable && (
                  <Button
                    variant="ghost"
                    size="icon-sm"
                    aria-label={t(($) => $['interviewPreparation.removeMaterial'], {
                      name: content?.name ?? item.slug,
                    })}
                    onClick={() =>
                      onChange({
                        ...value,
                        selection: {
                          ...value.selection,
                          materials: value.selection.materials.filter((x) => x.slug !== item.slug),
                        },
                      })
                    }
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                )}
              </div>
            );
          })}
          {editable && value.section.criterionSlugs.length > 0 && (
            <div className="flex flex-wrap items-end gap-3">
              <FieldSelect
                className="min-w-0 flex-1"
                label={t(($) => $['interviewPreparation.selectFor'])}
                value={personId}
                options={assignmentOptions}
                onChange={setPersonId}
              />
              <Button
                variant="outline"
                disabled={!personId || !selectedIds.includes(personId)}
                onClick={() => setPicking(true)}
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $['interviewPreparation.addMaterial'])}
              </Button>
            </div>
          )}
        </section>
      </CardContent>
      <Sheet open={picking && editable} onOpenChange={setPicking}>
        <SheetContent className="w-full sm:max-w-3xl">
          <SheetHeader>
            <SheetTitle>{t(($) => $['interviewPreparation.addMaterial'])}</SheetTitle>
            <SheetDescription>{t(($) => $['interviewPreparation.materialHelp'])}</SheetDescription>
          </SheetHeader>
          <div className="min-h-0 overflow-y-auto p-5">
            {personId && (
              <PreparationMaterialPicker
                key={personId}
                organizationSlug={organizationSlug}
                considerationSlug={record.considerationSlug}
                sectionKey={value.section.key}
                personId={personId}
                selectedSlugs={value.selection.materials.map((x) => x.slug)}
                onSelect={(item) => {
                  setAdded((previous) => [...previous.filter((x) => x.slug !== item.slug), item]);
                  onChange({
                    ...value,
                    selection: {
                      ...value.selection,
                      materials: [
                        ...value.selection.materials,
                        { slug: item.slug, revision: item.revision, personId },
                      ],
                    },
                  });
                }}
              />
            )}
          </div>
        </SheetContent>
      </Sheet>
    </Card>
  );
}
