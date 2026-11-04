import { useTranslation } from '@umbrine/i18n';
import { InterviewContentGuidancePreview } from './InterviewContentGuidancePreview';
import type { ContentText, Draft } from './api';
export function InterviewContentPreview({
  content,
  organizationSlug,
  context,
  criteria = [],
}: {
  content: ContentText;
  context?: string;
} & (
  | { criteria?: never; organizationSlug?: never }
  | { criteria: Draft['criteria']; organizationSlug: string }
)) {
  const { t } = useTranslation('hiring');
  const sections = [
    { label: t(($) => $['technology.context']), value: content.technologyContext },
    { label: t(($) => $['content.prompt']), value: content.prompt },
    { label: t(($) => $['content.concepts']), value: content.concepts },
    { label: t(($) => $['content.positiveSignals']), value: content.positiveSignals },
    { label: t(($) => $['content.redFlags']), value: content.redFlags },
    { label: t(($) => $['content.followUps']), value: content.followUps },
    { label: t(($) => $['context']), value: context },
  ];
  return (
    <div className="grid min-w-0 gap-5">
      <h2 className="m-0 text-base font-semibold wrap-break-word">{content.name}</h2>
      <p className="m-0 text-xs text-muted-foreground">
        {content.estimatedMinutes == null
          ? t(($) => $['content.durationUnknown'])
          : t(($) => $['content.duration'], { minutes: content.estimatedMinutes })}
      </p>
      {sections
        .filter((section) => section.value)
        .map((section) => (
          <section key={section.label} className="grid gap-2">
            <h3 className="m-0 text-sm font-semibold">{section.label}</h3>
            <p className="m-0 whitespace-pre-wrap wrap-break-word text-sm">{section.value}</p>
          </section>
        ))}
      {organizationSlug &&
        criteria
          .filter((reference) => reference.levelGuidance.length > 0)
          .map((reference) => (
            <InterviewContentGuidancePreview
              key={reference.criterionSlug}
              organizationSlug={organizationSlug}
              reference={reference}
            />
          ))}
    </div>
  );
}
