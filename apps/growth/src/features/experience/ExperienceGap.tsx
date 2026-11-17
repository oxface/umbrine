import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import type { components } from '@umbrine/api-client/schema';
import { experienceApi, experienceKey } from './api';
type Skill = components['schemas']['SkillDraft'];
export function ExperienceGap({
  organizationSlug,
  personSlug,
  skillSlug,
  levelKey,
  rubric,
  pointKey,
}: {
  organizationSlug: string;
  personSlug?: string;
  skillSlug: string;
  levelKey: string;
  rubric: Skill;
  pointKey?: string | null;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('experience');
  const index = rubric.levels.findIndex((level) => level.key === levelKey);
  const level = rubric.levels[index];
  const required = level
    ? Math.max(
        0,
        ...(level.includesLowerLevels ? rubric.levels.slice(0, index + 1) : [level])
          .flatMap((l) => l.points)
          .filter((point) => !pointKey || point.key === pointKey)
          .map((point) => Number(point.requiredXp ?? 0)),
      )
    : 0;
  const query = useQuery({
    queryKey: [...experienceKey(user.id, organizationSlug), personSlug ?? 'own', 'workspace'],
    queryFn: () => experienceApi.workspace(organizationSlug, personSlug),
    enabled: required > 0,
    meta: { errorDisplay: 'inline' },
  });
  if (!required) return <span>—</span>;
  const workspace = query.error ? undefined : query.data;
  const claim = workspace?.claimed.find((skill) => skill.skillSlug === skillSlug);
  const confirmed = workspace?.confirmed.find((skill) => skill.skillSlug === skillSlug);
  const comparable =
    confirmed &&
    Number(confirmed.policy.activeMonthsPerXp) === Number(workspace?.policy?.activeMonthsPerXp);
  return (
    <div className="space-y-1 text-sm">
      <p>
        {t(($) => $.threshold)}: {required}
      </p>
      {workspace && (
        <>
          <p>
            {t(($) => $.claimed)}: {claim?.xp ?? '—'}
          </p>
          <p>
            {t(($) => $.confirmed)}: {confirmed?.xp ?? '—'}
          </p>
          <p
            className={
              comparable && Number(confirmed.xp) >= required
                ? 'text-muted-foreground'
                : 'font-medium'
            }
          >
            {t(($) => $.xpGap)}:{' '}
            {workspace.policy && (!confirmed || comparable)
              ? Math.max(0, required - Number(confirmed?.xp ?? 0))
              : '—'}
          </p>
        </>
      )}
      {confirmed && workspace?.policy && !comparable && (
        <p className="text-xs text-muted-foreground">{t(($) => $.differentPolicy)}</p>
      )}
      {query.error && (
        <p className="text-muted-foreground" title={t(($) => $.noAccess)}>
          {t(($) => $.unavailable)}
        </p>
      )}
      {query.isPending && !query.error && <p role="status">{t(($) => $.loading)}</p>}
    </div>
  );
}
