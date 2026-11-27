import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import type { Project } from './api';
import { ProjectEndingPanel } from './ProjectEndingPanel';

export function ProjectLifecyclePanel({
  organizationSlug,
  project,
  canEnd,
}: {
  organizationSlug: string;
  project: Project;
  canEnd: boolean;
}) {
  const { t } = useTranslation('projects');
  const [action, setAction] = useState<'complete' | 'cancel'>();
  const status = project.status ?? 'Active';

  return (
    <section
      aria-label={t(($) => $.projectStatus)}
      className="grid gap-3 rounded-lg border border-border bg-card p-4"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-sm font-medium">{t(($) => $.projectStatus)}</span>
          <Badge variant="secondary">{t(($) => $.lifecycleStatus[status])}</Badge>
          {project.endedOn && (
            <time className="text-sm text-muted-foreground" dateTime={project.endedOn}>
              {project.endedOn}
            </time>
          )}
        </div>
        {canEnd && status === 'Active' && (
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" size="sm" onClick={() => setAction('complete')}>
              {t(($) => $.completeProject)}
            </Button>
            <Button variant="outline" size="sm" onClick={() => setAction('cancel')}>
              {t(($) => $.cancelProject)}
            </Button>
          </div>
        )}
      </div>
      {project.cancellationReason && (
        <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">
          {project.cancellationReason}
        </p>
      )}
      {action && (
        <ProjectEndingPanel
          key={action}
          organizationSlug={organizationSlug}
          projectId={project.id}
          action={action}
          onClose={() => setAction(undefined)}
        />
      )}
    </section>
  );
}
