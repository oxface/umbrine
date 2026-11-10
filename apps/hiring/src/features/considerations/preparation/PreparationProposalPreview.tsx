import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { components } from '@umbrine/api-client/schema';
import { PreparationMaterialGroup } from './PreparationMaterialGroup';
import { PreparationMaterialLinks } from './PreparationMaterialLinks';
import type { InterviewPreparation } from './api';

export function PreparationProposalPreview({
  proposal,
  record,
  organizationSlug,
  materials = record.selectedMaterials,
}: {
  proposal: components['schemas']['InterviewPreparationProposal'];
  record: InterviewPreparation;
  organizationSlug: string;
  materials?: InterviewPreparation['selectedMaterials'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-5">
      <Markdown>{proposal.summary}</Markdown>
      {proposal.sections.map((section) => (
        <section
          key={section.sectionKey}
          className="grid gap-3 rounded-lg border border-border p-4"
        >
          <h3 className="m-0 text-base font-semibold">
            {record.blueprint.content.sections.find((x) => x.key === section.sectionKey)?.title ??
              section.sectionKey}
          </h3>
          <p className="m-0 text-sm text-muted-foreground">
            {section.participantIds
              .map(
                (id) =>
                  record.pool.members.find((x) => x.personId === id)?.displayName ??
                  t(($) => $['interviewPreparation.unavailable']),
              )
              .join(', ')}
          </p>
          <Markdown>{section.deliveryNotes ?? ''}</Markdown>
          {section.materials.length === 0 && (
            <PreparationMaterialLinks
              organizationSlug={organizationSlug}
              record={record}
              sectionKey={section.sectionKey}
            />
          )}
          {section.materials.length > 0 &&
            [false, true].map((isBackup) => {
              const selected = section.materials.filter(
                (item) => Boolean(item.isBackup) === isBackup,
              );
              return (
                <PreparationMaterialGroup
                  key={String(isBackup)}
                  isBackup={isBackup}
                  count={selected.length}
                >
                  {selected.map((item) => (
                    <div key={item.slug} className="grid gap-2 border-t border-border pt-3">
                      <Link
                        className="text-sm underline"
                        to="/organizations/$organizationSlug/interview-content/$itemSlug/revisions/$revisionNumber"
                        params={{
                          organizationSlug,
                          itemSlug: item.slug,
                          revisionNumber: String(item.revision),
                        }}
                      >
                        {materials.find(
                          (source) =>
                            source.slug === item.slug && source.revision === item.revision,
                        )?.name ?? item.slug}{' '}
                        · {item.revision}
                      </Link>
                      <span className="text-xs text-muted-foreground">
                        {
                          record.pool.members.find((person) => person.personId === item.personId)
                            ?.displayName
                        }
                      </span>
                      <Markdown>{item.rationale ?? ''}</Markdown>
                      {item.plannedMinutes != null && (
                        <p className="m-0 text-xs text-muted-foreground">
                          {t(($) => $['interviewPreparation.budget'], {
                            minutes: Number(item.plannedMinutes),
                          })}
                        </p>
                      )}
                      {item.discussionGuide && (
                        <div className="grid gap-2">
                          <h4 className="m-0 text-sm font-medium">
                            {t(($) => $['interviewPreparation.discussionGuide'])}
                          </h4>
                          <Markdown>{item.discussionGuide}</Markdown>
                        </div>
                      )}
                    </div>
                  ))}
                </PreparationMaterialGroup>
              );
            })}
        </section>
      ))}
    </div>
  );
}
