import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api as criteriaApi } from '@/features/criteria/api';
import type { Draft } from './api';

// Resolve labels from the referenced rubric; model output owns keys, not authoritative names.
export function InterviewContentGuidancePreview({
  organizationSlug,
  reference,
}: {
  organizationSlug: string;
  reference: Draft['criteria'][number];
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const query = useQuery({
    queryKey: [
      'criterion-revision',
      account.user.id,
      organizationSlug,
      reference.criterionSlug,
      String(reference.revision),
    ],
    queryFn: () =>
      criteriaApi.getRevision(
        organizationSlug,
        reference.criterionSlug,
        Number(reference.revision),
      ),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="grid gap-3">
      <h3 className="m-0 text-sm font-semibold">
        {query.data?.content.name ||
          t(($) => $[query.isPending ? 'content.loading' : 'content.criterionUnavailable'])}
      </h3>
      <ErrorMessage error={query.error} />
      {reference.levelGuidance.map((guidance) => {
        const level = query.data?.content.levels.find((level) => level.key === guidance.levelKey);
        return (
          <section key={guidance.levelKey} className="grid gap-2 rounded-lg bg-muted/40 p-3">
            <h4 className="m-0 text-sm font-semibold">
              {level?.label ||
                t(($) => $[query.isPending ? 'content.loading' : 'content.levelUnavailable'])}
            </h4>
            <p className="m-0 whitespace-pre-wrap text-sm">
              <span className="font-medium">{t(($) => $['content.levelSignals'])}: </span>
              {guidance.signals}
            </p>
            <p className="m-0 whitespace-pre-wrap text-sm">
              <span className="font-medium">{t(($) => $['content.levelFollowUps'])}: </span>
              {guidance.followUps}
            </p>
          </section>
        );
      })}
    </section>
  );
}
