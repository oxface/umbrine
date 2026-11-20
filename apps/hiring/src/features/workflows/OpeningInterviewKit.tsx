import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import type { components } from '@umbrine/api-client/schema';
import { api as contentApi } from '../interview-content/api';
import type { Blueprint, BlueprintContent } from '../openings/blueprint/api';

type KitQuestion = components['schemas']['HiringKitQuestion'];

export function OpeningInterviewKit({
  organizationSlug,
  sections,
  criteria,
  value,
  onChange,
  disabled,
}: {
  organizationSlug: string;
  sections: BlueprintContent['sections'];
  criteria: Blueprint['opening']['source']['criteria'];
  value: KitQuestion[];
  onChange: (questions: KitQuestion[]) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [sectionKey, setSectionKey] = useState('');
  const [criterionSlug, setCriterionSlug] = useState('');
  const [search, setSearch] = useState('');
  const debounced = useDebouncedValue(search, 250);
  const section = sections.find((item) => item.key === sectionKey);
  const criterion = section?.criterionSlugs.includes(criterionSlug)
    ? criterionSlug
    : section?.criterionSlugs[0];
  const questions = useQuery({
    queryKey: ['workflow-kit-library', account.user.id, organizationSlug, criterion, debounced],
    queryFn: () =>
      contentApi.list(organizationSlug, {
        pageIndex: 0,
        pageSize: 25,
        search: debounced,
        state: 'published',
        kind: 'Question',
        sort: 'name',
        descending: false,
        criterionSlug: criterion,
      }),
    enabled: Boolean(criterion) && !disabled,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <fieldset className="grid gap-3 rounded-lg border p-4">
      <legend className="px-2 text-sm font-medium">{t(($) => $['workflow.kit'])}</legend>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['workflow.kitHelp'])}</p>
      {value.map((question) => (
        <div
          key={question.sectionKey + ':' + question.slug}
          className="flex items-center justify-between gap-3 text-sm"
        >
          <span>
            {sections.find((item) => item.key === question.sectionKey)?.title} ·{' '}
            {question.name || question.slug} ·{' '}
            {t(($) => $['revision'], { number: question.revision })}
          </span>
          <Button
            type="button"
            size="sm"
            variant="ghost"
            disabled={disabled}
            onClick={() => onChange(value.filter((item) => item !== question))}
          >
            {t(($) => $['workflow.removeKitQuestion'])}
          </Button>
        </div>
      ))}
      <FieldSelect
        label={t(($) => $['workflow.kitSection'])}
        value={section?.key ?? ''}
        disabled={disabled}
        options={sections
          .filter((item) => item.criterionSlugs.length > 0)
          .map((item) => ({ value: item.key, label: item.title }))}
        onChange={(key) => {
          setSectionKey(key);
          setCriterionSlug('');
          setSearch('');
        }}
      />
      {section && criterion && (
        <>
          {section.criterionSlugs.length > 1 && (
            <FieldSelect
              label={t(($) => $['blueprint.criteria'])}
              value={criterion}
              disabled={disabled}
              options={section.criterionSlugs.map((slug) => {
                const source = criteria.find((item) => item.criterionSlug === slug);
                return {
                  value: slug,
                  label: source
                    ? `${source.content.name} · ${t(($) => $['revision'], { number: source.revision })}`
                    : slug,
                };
              })}
              onChange={setCriterionSlug}
            />
          )}
          <FieldSelect
            key={section.key + ':' + criterion}
            label={t(($) => $['workflow.pinQuestion'])}
            value=""
            disabled={disabled}
            loading={questions.isFetching}
            error={questions.error}
            onRetry={() => void questions.refetch()}
            onSearch={setSearch}
            options={(questions.data?.items ?? [])
              .filter(
                (item) =>
                  item.publishedRevision &&
                  !value.some(
                    (question) =>
                      question.sectionKey === section.key && question.slug === item.slug,
                  ),
              )
              .map((item) => ({ value: item.slug, label: item.name }))}
            onChange={(slug) => {
              const item = questions.data?.items.find((question) => question.slug === slug);
              if (item?.publishedRevision)
                onChange([
                  ...value,
                  {
                    sectionKey: section.key,
                    slug,
                    revision: item.publishedRevision,
                    name: item.name,
                  },
                ]);
              setSearch('');
            }}
          />
        </>
      )}
    </fieldset>
  );
}
