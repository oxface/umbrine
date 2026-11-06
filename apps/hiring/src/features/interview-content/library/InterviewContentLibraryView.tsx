import { Link } from '@tanstack/react-router';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import type { Kind } from '../api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { LibraryCollection } from '../../../shared/library/LibraryCollection';
import { useInterviewContentList } from './useInterviewContentList';

export function InterviewContentLibraryView({
  organizationSlug,
  criterionSlug,
}: {
  organizationSlug: string;
  criterionSlug?: string;
}) {
  const { t } = useTranslation('hiring');
  const { query, create, collection, canCreate, permissionError, kind, setKind } =
    useInterviewContentList(organizationSlug, criterionSlug);
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          {criterionSlug ? (
            <h2 className="mb-2">{t(($) => $['content.title'])}</h2>
          ) : (
            <h1 className="mb-2">{t(($) => $['content.title'])}</h1>
          )}
          <p className="m-0 text-sm">{t(($) => $['content.description'])}</p>
        </div>
        {canCreate && (
          <div className="flex flex-wrap gap-3">
            <Button
              variant="outline"
              disabled={create.isPending}
              onClick={() => create.mutate('PracticalExercise')}
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['content.newExercise'])}
            </Button>
            <Button disabled={create.isPending} onClick={() => create.mutate('Question')}>
              <PlusIcon aria-hidden="true" />
              {t(($) => $['content.newQuestion'])}
            </Button>
          </div>
        )}
      </div>
      <ErrorMessage error={permissionError ?? create.error ?? query.error} />
      <LibraryCollection
        stateOptions={[
          { value: '', label: t(($) => $['anyState']) },
          { value: 'draft', label: t(($) => $['hasDraft']) },
          { value: 'published', label: t(($) => $['hasPublished']) },
          { value: 'archived', label: t(($) => $['content.archived']) },
        ]}
        filters={
          <FieldSelect
            label={t(($) => $['content.kind'])}
            value={kind}
            options={[
              { value: '', label: t(($) => $['content.anyKind']) },
              { value: 'Question', label: t(($) => $['content.kind.Question']) },
              { value: 'PracticalExercise', label: t(($) => $['content.kind.PracticalExercise']) },
            ]}
            onChange={(value) => setKind(value as Kind | '')}
          />
        }
        collection={collection}
        query={query}
        labels={{
          title: t(($) => $['content.title']),
          description: t(($) => $['content.description']),
          search: t(($) => $['content.search']),
          loading: t(($) => $['content.loading']),
          empty: t(($) => $['content.empty']),
        }}
        recordLink={(record) => (
          <Link
            to="/organizations/$organizationSlug/interview-content/$itemSlug"
            params={{ organizationSlug, itemSlug: record.slug }}
            search={{ fromCriterion: criterionSlug }}
          />
        )}
      />
    </div>
  );
}
