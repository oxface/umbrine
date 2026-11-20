import { TextField } from '@umbrine/ui/components/text-field';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { InterviewerExpertiseSheet } from '../../interviewers/InterviewerExpertiseSheet';
import type { PoolMember } from '../../interviewers/api';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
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
import { PreparationMaterialCard } from './PreparationMaterialCard';
import { PreparationMaterialGroup } from './PreparationMaterialGroup';
import { PreparationSectionChecks } from './PreparationSectionChecks';
import { PreparationMaterialPicker } from './PreparationMaterialPicker';
import type { PreparedSection, InterviewPreparation, PreparationMaterial } from './api';

export function PreparationSection({
  organizationSlug,
  record,
  value,
  onChange,
  editable,
  checksPending,
  poolRefreshing,
}: {
  organizationSlug: string;
  record: InterviewPreparation;
  value: PreparedSection;
  onChange: (next: PreparedSection) => void;
  editable: boolean;
  checksPending: boolean;
  poolRefreshing: boolean;
}) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const [qualifying, setQualifying] = useState<PoolMember | null>(null);
  const [picking, setPicking] = useState(false);
  const [personId, setPersonId] = useState('');
  const [added, setAdded] = useState<PreparationMaterial[]>([]);
  const selectedIds = value.selection.participantIds;
  const participants = record.pool.members.filter(
    (x) => x.isActive || selectedIds.includes(x.personId),
  );
  const assignable = participants.filter((x) => selectedIds.includes(x.personId) && x.isActive);
  const materialPersonId =
    assignable.length === 1
      ? assignable[0]!.personId
      : assignable.some((person) => person.personId === personId)
        ? personId
        : '';
  const assignmentOptions = [
    { value: '', label: t(($) => $['interviewPreparation.chooseParticipant']) },
    ...assignable.map((x) => ({ value: x.personId, label: x.displayName })),
  ];
  const kitQuestions = (record.kitQuestions ?? []).filter(
    (question) => question.sectionKey === value.section.key,
  );
  const inheritedMaterials = (ids: string[]) =>
    kitQuestions.flatMap((question) => {
      const eligible = ids.filter((id) => question.eligiblePersonIds.includes(id));
      return eligible.length === 1 &&
        !value.selection.materials.some((item) => item.slug === question.slug)
        ? [{ slug: question.slug, revision: question.revision, personId: eligible[0] }]
        : [];
    });
  const eligibleKit = inheritedMaterials(selectedIds);
  const material = [
    ...record.selectedMaterials,
    ...kitQuestions.flatMap((question) => (question.material ? [question.material] : [])),
    ...added,
  ];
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
        <PreparationSectionChecks
          record={record}
          section={value.section}
          analysis={record.analysis.find((x) => x.sectionKey === value.section.key)}
          pending={checksPending}
        />
        <TextField
          label={t(($) => $['interviewPreparation.deliveryNotes'])}
          rows={3}
          maxLength={8000}
          value={value.selection.deliveryNotes ?? ''}
          disabled={!editable}
          onChange={(deliveryNotes) =>
            onChange({ ...value, selection: { ...value.selection, deliveryNotes } })
          }
        />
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
                        ? [
                            ...value.selection.materials,
                            ...(selectedIds.length === 0
                              ? inheritedMaterials([person.personId])
                              : []),
                          ]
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
              {t(($) => $[poolRefreshing ? 'pool.loading' : 'interviewPreparation.noParticipants'])}
            </p>
          )}
        </fieldset>
        {kitQuestions.length > 0 && (
          <div className="grid gap-2 rounded-md border p-3 text-sm">
            <p className="m-0 font-medium">{t(($) => $['workflow.kit'])}</p>
            {kitQuestions.map((question) => (
              <p key={question.slug} className="m-0 text-muted-foreground">
                {question.name} · {t(($) => $['revision'], { number: question.revision })} ·{' '}
                {t(
                  ($) =>
                    $[
                      value.selection.materials.some((item) => item.slug === question.slug)
                        ? 'workflow.kitIncluded'
                        : question.eligiblePersonIds.some((id) => selectedIds.includes(id))
                          ? 'workflow.kitAvailable'
                          : 'workflow.kitNeedsReview'
                    ],
                )}
              </p>
            ))}
            {editable && eligibleKit.length > 0 && (
              <Button
                variant="outline"
                size="sm"
                className="justify-self-start"
                onClick={() =>
                  onChange({
                    ...value,
                    selection: {
                      ...value.selection,
                      materials: [...value.selection.materials, ...eligibleKit],
                    },
                  })
                }
              >
                {t(($) => $['workflow.useKitQuestions'])}
              </Button>
            )}
          </div>
        )}
        <div className="grid min-w-0 gap-6">
          {(value.section.criterionSlugs.length > 0 || value.selection.materials.length > 0) &&
            [false, true].map((isBackup) => {
              const selected = value.selection.materials.filter(
                (item) => Boolean(item.isBackup) === isBackup,
              );
              return (
                <PreparationMaterialGroup
                  key={String(isBackup)}
                  isBackup={isBackup}
                  count={selected.length}
                >
                  {selected.map((item, index) => (
                    <PreparationMaterialCard
                      key={item.slug}
                      organizationSlug={organizationSlug}
                      item={item}
                      content={material.find(
                        (source) => source.slug === item.slug && source.revision === item.revision,
                      )}
                      participants={participants}
                      index={index}
                      editable={editable}
                      onChange={(next) =>
                        onChange({
                          ...value,
                          selection: {
                            ...value.selection,
                            materials: value.selection.materials.map((source) =>
                              source.slug === item.slug ? next : source,
                            ),
                          },
                        })
                      }
                      onRemove={() =>
                        onChange({
                          ...value,
                          selection: {
                            ...value.selection,
                            materials: value.selection.materials.filter(
                              (source) => source.slug !== item.slug,
                            ),
                          },
                        })
                      }
                    />
                  ))}
                </PreparationMaterialGroup>
              );
            })}
          {editable && value.section.criterionSlugs.length > 0 && (
            <div className="flex flex-wrap items-end gap-3">
              {assignable.length === 1 ? (
                <p className="m-0 flex-1 text-sm text-muted-foreground">
                  {t(($) => $['interviewPreparation.assignedTo'], {
                    name: assignable[0]!.displayName,
                  })}
                </p>
              ) : (
                <FieldSelect
                  className="min-w-0 flex-1"
                  label={t(($) => $['interviewPreparation.selectFor'])}
                  value={materialPersonId}
                  options={assignmentOptions}
                  onChange={setPersonId}
                />
              )}
              <Button
                variant="outline"
                disabled={!materialPersonId}
                onClick={() => setPicking(true)}
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $['interviewPreparation.addMaterial'])}
              </Button>
            </div>
          )}
        </div>
      </CardContent>
      <Sheet open={picking && editable && Boolean(materialPersonId)} onOpenChange={setPicking}>
        <SheetContent className="data-[side=right]:w-full data-[side=right]:sm:max-w-xl">
          <SheetHeader>
            <SheetTitle>{t(($) => $['interviewPreparation.addMaterial'])}</SheetTitle>
            <SheetDescription>{t(($) => $['interviewPreparation.materialHelp'])}</SheetDescription>
            {permissions.canMaintainInterviewers &&
              assignable.some((person) => person.personId === materialPersonId) && (
                <div className="grid gap-2">
                  <p className="m-0 text-sm text-muted-foreground">
                    {record.pool.coverage
                      .filter((criterion) =>
                        value.section.criterionSlugs.includes(criterion.criterionSlug),
                      )
                      .map(
                        (criterion) =>
                          `${criterion.name} · ${t(($) => $['revision'], { number: criterion.revision })}`,
                      )
                      .join(', ')}
                  </p>
                  <Button
                    variant="outline"
                    className="justify-self-start"
                    onClick={() => {
                      setPicking(false);
                      setQualifying(
                        assignable.find((person) => person.personId === materialPersonId) ?? null,
                      );
                    }}
                  >
                    {t(($) => $['interviewPreparation.fixExpertise'])}
                  </Button>
                </div>
              )}
          </SheetHeader>
          <div className="flex min-h-0 flex-1 flex-col px-5 pb-5">
            {materialPersonId && (
              <PreparationMaterialPicker
                key={materialPersonId}
                organizationSlug={organizationSlug}
                considerationSlug={record.considerationSlug}
                sectionKey={value.section.key}
                activityKey={Number(record.activityKey ?? 0)}
                personId={materialPersonId}
                selectedSlugs={value.selection.materials.map((x) => x.slug)}
                onSelect={(item) => {
                  setAdded((previous) => [...previous.filter((x) => x.slug !== item.slug), item]);
                  onChange({
                    ...value,
                    selection: {
                      ...value.selection,
                      materials: [
                        ...value.selection.materials,
                        {
                          slug: item.slug,
                          revision: item.revision,
                          personId: materialPersonId,
                          isBackup: false,
                          rationale: '',
                        },
                      ],
                    },
                  });
                }}
              />
            )}
          </div>
        </SheetContent>
      </Sheet>
      {qualifying && (
        <InterviewerExpertiseSheet
          organizationSlug={organizationSlug}
          member={qualifying}
          canMaintain
          onClose={() => {
            setQualifying(null);
            setPicking(true);
          }}
        />
      )}
    </Card>
  );
}
