import { useTranslation } from '@umbrine/i18n';
import type { BlueprintContent, Blueprint } from './api';
export function OpeningBlueprintPreview({
  content,
  opening,
}: {
  content: BlueprintContent;
  opening: Blueprint['opening'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-4">
      <h3 className="m-0 text-base font-semibold wrap-break-word">{content.name}</h3>
      <p className="m-0 whitespace-pre-wrap text-sm">{content.description}</p>
      <p className="m-0 text-sm">
        {t(($) => $['blueprint.totalBudget'])}:{' '}
        {content.totalMinutes ?? t(($) => $['blueprint.unknown'])}
      </p>
      {content.sections.map((section, index) => (
        <section key={section.key} className="grid gap-2 rounded-lg border border-border p-3">
          <h4 className="m-0 text-sm font-semibold wrap-break-word">
            {index + 1}. {section.title}
          </h4>
          <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{section.objective}</p>
          <p className="m-0 text-xs text-muted-foreground">
            {section.responsibility || t(($) => $['blueprint.unassigned'])} ·{' '}
            {section.minutes == null
              ? t(($) => $['blueprint.unknown'])
              : t(($) => $['blueprint.minutes'], { count: Number(section.minutes) })}
          </p>
          <p className="m-0 text-xs wrap-break-word">
            {section.criterionSlugs
              .map(
                (slug) =>
                  opening.source.criteria.find((c) => c.criterionSlug === slug)?.content.name ??
                  slug,
              )
              .join(', ') || t(($) => $['blueprint.structural'])}
          </p>
        </section>
      ))}
    </div>
  );
}
