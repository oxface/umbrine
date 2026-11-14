import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { LibraryCollection } from '@umbrine/ui/components/library-collection';
import { useSkillsList } from './useSkillsList';
import { TagChoices } from './TagChoices';
import { SkillLifecycleDialog } from './SkillLifecycleDialog';
export function SkillsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const state = useSkillsList(organizationSlug);
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2">{t(($) => $.skills)}</h1>
            <ContextHelp label={t(($) => $.skills)} article="growth/framework" section="skills" />
          </div>
          <p className="m-0 text-sm">{t(($) => $.skillsDescription)}</p>
        </div>
        {state.permissions.maintain && (
          <Button disabled={state.create.isPending} onClick={() => state.create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.newSkill)}
          </Button>
        )}
      </div>
      <ErrorMessage
        error={
          state.permissions.query.error ??
          state.query.error ??
          state.tags.error ??
          state.create.error
        }
      />
      {!state.permissions.query.isPending &&
        !state.permissions.view &&
        !state.permissions.query.error && <p>{t(($) => $.noAccess)}</p>}
      {state.permissions.view && (
        <>
          <details>
            <summary className="cursor-pointer text-sm font-medium">
              {t(($) => $.tagFilter)}
            </summary>
            <p className="text-sm">{t(($) => $.tagFilterHelp)}</p>
            <TagChoices
              tags={state.tags.data ?? []}
              selected={state.tagIds}
              onChange={(ids) => {
                state.setTagIds(ids);
                state.list.setPageIndex(0);
              }}
            />
          </details>
          <LibraryCollection
            collection={state.collection}
            query={state.query}
            labels={{
              title: t(($) => $.skills),
              description: t(($) => $.skillsDescription),
              search: t(($) => $.search),
              loading: t(($) => $.loading),
              empty: t(($) => $.empty),
            }}
            stateOptions={[
              { value: '', label: t(($) => $.activeSkills) },
              { value: 'draft', label: t(($) => $.draft) },
              { value: 'published', label: t(($) => $.published) },
              { value: 'archived', label: t(($) => $.archived) },
            ]}
            recordLink={(record) => (
              <Link
                to="/organizations/$organizationSlug/skills/$skillSlug"
                params={{ organizationSlug, skillSlug: record.slug }}
              />
            )}
          />
        </>
      )}
      {state.selected && (
        <SkillLifecycleDialog
          key={`${state.selected.slug}:${state.selected.version}`}
          organizationSlug={organizationSlug}
          record={state.selected}
          onClose={() => state.setSelected(null)}
          onChanged={state.refresh}
        />
      )}
    </div>
  );
}
