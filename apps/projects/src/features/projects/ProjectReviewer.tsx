import { useState } from 'react';
import { PencilIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { ProjectTimeReportReviewer } from './api';
import { candidateOptions } from './candidate-options';
import { ProjectReviewerEditor } from './ProjectReviewerEditor';
import { useProjectReviewer, useProjectReviewerCandidates } from './useProjectReviewer';

export function ProjectReviewer({
  organizationSlug,
  projectId,
}: {
  organizationSlug: string;
  projectId: string;
}) {
  const { t } = useTranslation('projects');
  const reviewer = useProjectReviewer(organizationSlug, projectId);
  const candidates = useProjectReviewerCandidates(organizationSlug);
  const [editor, setEditor] = useState<ProjectTimeReportReviewer>();

  return (
    <section className="space-y-3">
      <div className="space-y-1">
        <h2 className="m-0 text-base font-semibold">{t(($) => $.timeReportReviewers)}</h2>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.reviewerDecisionHelp)}</p>
      </div>
      <QueryContent state={reviewer} loading={t(($) => $.loadingTimeReportReviewers)}>
        {(settings) => (
          <QueryContent state={candidates} loading={t(($) => $.loadingPeople)}>
            {(people) => {
              const options = candidateOptions(people, ({ displayName, slug }) =>
                t(($) => $.personWithAddress, { person: displayName, address: slug }),
              );
              const reviewerName = (id: string) =>
                options.find((person) => person.value === id)?.label ??
                t(($) => $.unavailablePerson);
              return (
                <>
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <dl className="m-0 grid flex-1 gap-3 sm:grid-cols-2">
                      <div>
                        <dt className="text-sm text-muted-foreground">
                          {t(($) => $.primaryReviewer)}
                        </dt>
                        <dd className="m-0 font-medium wrap-break-word">
                          {settings.personId
                            ? reviewerName(settings.personId)
                            : t(($) => $.noPrimaryReviewer)}
                          {settings.primaryReadmissionToApprove && (
                            <p className="m-0 text-sm font-normal text-muted-foreground">
                              {t(($) => $.designationRequiresReapproval)}
                            </p>
                          )}
                        </dd>
                      </div>
                      <div>
                        <dt className="text-sm text-muted-foreground">
                          {t(($) => $.substituteReviewer)}
                        </dt>
                        <dd className="m-0 font-medium wrap-break-word">
                          {settings.substitutePersonId
                            ? reviewerName(settings.substitutePersonId)
                            : t(($) => $.noSubstituteReviewer)}
                          {settings.substituteReadmissionToApprove && (
                            <p className="m-0 text-sm font-normal text-muted-foreground">
                              {t(($) => $.designationRequiresReapproval)}
                            </p>
                          )}
                        </dd>
                      </div>
                    </dl>
                    <Button size="sm" variant="outline" onClick={() => setEditor(settings)}>
                      <PencilIcon aria-hidden="true" />
                      {t(($) => $.changeTimeReportReviewers)}
                    </Button>
                  </div>
                  {editor && (
                    <ProjectReviewerEditor
                      organizationSlug={organizationSlug}
                      projectId={projectId}
                      expected={editor}
                      options={options}
                      onClose={() => setEditor(undefined)}
                    />
                  )}
                </>
              );
            }}
          </QueryContent>
        )}
      </QueryContent>
    </section>
  );
}
