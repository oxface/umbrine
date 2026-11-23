import { useState } from 'react';
import { PencilIcon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import type { Project, ProjectArticle } from './api';
import { ProjectArticleEditor } from './ProjectArticleEditor';
import { ProjectCollection, type ProjectColumn } from './ProjectCollection';

export function ProjectArticles({
  organizationSlug,
  project,
  canEdit,
}: {
  organizationSlug: string;
  project: Project;
  canEdit: boolean;
}) {
  const { t } = useTranslation('projects');
  const [editor, setEditor] = useState<{ article?: ProjectArticle }>();
  const columns: ProjectColumn<ProjectArticle>[] = [
    {
      id: 'name',
      header: t(($) => $.articleName),
      accessorKey: 'name',
      cell: ({ row }) => (
        <span className="whitespace-normal wrap-break-word">{row.original.name}</span>
      ),
    },
  ];
  if (canEdit) {
    columns.push({
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex justify-end">
          <Button
            size="icon-sm"
            variant="outline"
            aria-label={t(($) => $.renameArticleFor, { article: row.original.name })}
            onClick={() => setEditor({ article: row.original })}
          >
            <PencilIcon aria-hidden="true" />
          </Button>
        </div>
      ),
    });
  }

  return (
    <div className="space-y-3">
      <h2 className="m-0 text-base font-semibold">{t(($) => $.reportingArticles)}</h2>
      <ProjectCollection
        columns={columns}
        rows={project.articles}
        label={t(($) => $.reportingArticles)}
        searchLabel={t(($) => $.searchArticles)}
        empty={t(($) => $.noArticles)}
        recordLabel={(article) => article.name}
        command={
          canEdit && (
            <Button onClick={() => setEditor({})}>
              <PlusIcon aria-hidden="true" />
              {t(($) => $.addArticle)}
            </Button>
          )
        }
      />
      {canEdit && editor && (
        <ProjectArticleEditor
          organizationSlug={organizationSlug}
          projectId={project.id}
          article={editor.article}
          onClose={() => setEditor(undefined)}
        />
      )}
    </div>
  );
}
