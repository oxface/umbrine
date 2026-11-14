import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { LibraryCollection } from '../../../shared/library/LibraryCollection';
import { useOpeningTypesList } from './useOpeningTypesList';

export function OpeningTypesView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const { query, create, collection, canCreate, permissionError } =
    useOpeningTypesList(organizationSlug);
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2">{t(($) => $['types.title'])}</h1>
            <ContextHelp
              article="hiring/preparation"
              section="definitions"
              label={t(($) => $['types.title'])}
            />
          </div>
          <p className="m-0 text-sm">{t(($) => $['types.description'])}</p>
        </div>
        {canCreate && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['types.new'])}
          </Button>
        )}
      </div>
      <ErrorMessage error={permissionError ?? create.error ?? query.error} />
      <LibraryCollection
        collection={collection}
        query={query}
        labels={{
          title: t(($) => $['types.title']),
          description: t(($) => $['types.description']),
          search: t(($) => $['types.search']),
          loading: t(($) => $['types.loading']),
          empty: t(($) => $['types.empty']),
        }}
        recordLink={(record) => (
          <Link
            to="/organizations/$organizationSlug/opening-types/$openingTypeSlug"
            params={{ organizationSlug, openingTypeSlug: record.slug }}
          />
        )}
      />
    </div>
  );
}
