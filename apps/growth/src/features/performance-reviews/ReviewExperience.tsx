import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Badge } from '@umbrine/ui/components/badge';
import type { Review, Finding, Scope } from './api';

export function ReviewExperience({
  scope,
  finding,
  sources,
  policy,
  result,
  consolidated,
  disabled,
  onChange,
}: {
  scope: Scope;
  finding: Finding;
  sources: Review['sources'];
  policy?: Review['experiencePolicy'];
  result?: NonNullable<Review['experienceResults']>[number];
  consolidated: boolean;
  disabled: boolean;
  onChange: (finding: Finding) => void;
}) {
  const { t } = useTranslation('experience');
  const choices = sources.filter(
    (source) => source.skillSlug === scope.skillSlug && source.experience,
  );
  const ids = finding.experienceConfirmation?.sourceIds ?? [];
  const saved = result && [...result.sourceIds].sort().join(':') === [...ids].sort().join(':');
  return (
    <section className="space-y-4">
      <h3>{t(($) => $.title)}</h3>
      <p className="text-sm text-muted-foreground">{t(($) => $.assessmentHelp)}</p>
      {policy ? (
        <p className="text-sm">
          {t(($) => $.appliedPolicy, {
            revision: policy.revision,
            months: policy.activeMonthsPerXp,
          })}
        </p>
      ) : (
        <p className="text-sm">{t(($) => $.noPolicy)}</p>
      )}
      {consolidated && policy && (
        <label className="flex items-start gap-3 text-sm">
          <Checkbox
            disabled={disabled}
            checked={!!finding.experienceConfirmation}
            onCheckedChange={(checked) =>
              onChange({ ...finding, experienceConfirmation: checked ? { sourceIds: [] } : null })
            }
          />
          <span>{t(($) => $.confirmXp)}</span>
        </label>
      )}
      {consolidated && !disabled && (
        <p className="text-sm text-muted-foreground">{t(($) => $.confirmationHelp)}</p>
      )}
      {!choices.length && <p>{t(($) => $.noExperience)}</p>}
      <div className="space-y-3">
        {choices.map((source) => (
          <div key={source.id} className="rounded-lg border border-border p-3">
            <label className="flex items-start gap-3">
              {consolidated && finding.experienceConfirmation && (
                <Checkbox
                  aria-label={`${t(($) => $.save)}: ${source.title}`}
                  checked={ids.includes(source.id)}
                  disabled={disabled}
                  onCheckedChange={(checked) =>
                    onChange({
                      ...finding,
                      experienceConfirmation: {
                        sourceIds: checked
                          ? [...ids, source.id]
                          : ids.filter((id) => id !== source.id),
                      },
                    })
                  }
                />
              )}
              <span className="min-w-0 space-y-2 text-sm">
                <span className="block font-medium">{source.title}</span>
                {source.kind === 'confirmed-experience' && (
                  <Badge variant="outline">{t(($) => $.sourcePrevious)}</Badge>
                )}
                {source.experience?.records.map((record) => (
                  <span className="block" key={`${record.entryId}:${record.version}`}>
                    {record.content.startsOn} – {record.content.endsOn} ·{' '}
                    {t(($) => $.sourceMonths, {
                      months:
                        record.content.skills.find((skill) => skill.skillSlug === scope.skillSlug)
                          ?.activeMonths ?? 0,
                    })}
                  </span>
                ))}
              </span>
            </label>
            <details className="mt-2 text-sm">
              <summary>{t(($) => $.evidence)}</summary>
              <p className="whitespace-pre-wrap">{source.description}</p>
              {source.evidence.map((item) => (
                <div key={item.key}>
                  <p className="whitespace-pre-wrap">{item.notes}</p>
                  {item.evidence.map((evidence, i) => (
                    <p key={i} className="whitespace-pre-wrap">
                      {evidence.label} · {evidence.url} {evidence.suppliedText}
                    </p>
                  ))}
                </div>
              ))}
            </details>
          </div>
        ))}
      </div>
      {finding.experienceConfirmation && !ids.length && (
        <p className="text-sm">{t(($) => $.selectedZero)}</p>
      )}
      {finding.experienceConfirmation && saved && (
        <p className="font-medium">
          {t(($) => $.savedCalculation, { months: result.activeMonths, xp: result.xp })}
        </p>
      )}
    </section>
  );
}
