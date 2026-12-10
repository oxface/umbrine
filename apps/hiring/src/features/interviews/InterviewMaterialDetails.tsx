import {
  Accordion,
  AccordionItem,
  AccordionTrigger,
  AccordionContent,
} from '@umbrine/ui/components/accordion';
import { ChevronDownIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { InterviewSession } from './api';
import type { ReactNode } from 'react';

export function InterviewGuidancePanel({
  title,
  children,
}: {
  title: string;
  children: ReactNode;
}) {
  return (
    <Collapsible className="rounded-lg border border-border">
      <CollapsibleTrigger
        className="group"
        render={
          <Button
            variant="ghost"
            className="h-auto min-h-11 w-full justify-between px-4 py-3 text-left whitespace-normal"
          />
        }
      >
        {title}
        <ChevronDownIcon
          aria-hidden="true"
          className="shrink-0 transition-transform group-aria-expanded:rotate-180"
        />
      </CollapsibleTrigger>
      <CollapsibleContent className="grid gap-4 px-4 pt-1 pb-4">{children}</CollapsibleContent>
    </Collapsible>
  );
}

export function InterviewCriterionDetails({
  criterion,
  inline = false,
}: {
  inline?: boolean;
  criterion: InterviewSession['criteria'][number];
}) {
  const { t } = useTranslation('hiring');
  const content = (
    <>
      <Markdown>{criterion.content.description}</Markdown>
      {criterion.unresolvedTargetLevelKey && (
        <p role="status" className="m-0 text-sm text-destructive">
          {t(($) => $['interviews.unresolvedTarget'], { key: criterion.unresolvedTargetLevelKey })}
        </p>
      )}
      {criterion.assessmentNotes && <Markdown>{criterion.assessmentNotes}</Markdown>}
      {criterion.content.levels.map((level) => (
        <div key={level.key}>
          <p className="mb-2 text-sm font-medium">
            {level.label}
            {criterion.targetLevelKey === level.key ? ` · ${t(($) => $['interviews.target'])}` : ''}
          </p>
          <Markdown>{level.description}</Markdown>
        </div>
      ))}
    </>
  );
  return inline ? (
    content
  ) : (
    <InterviewGuidancePanel title={criterion.content.name}>{content}</InterviewGuidancePanel>
  );
}

export function InterviewMaterialDetails({
  session,
  material,
}: {
  session: InterviewSession;
  material: InterviewSession['sections'][number]['materials'][number];
}) {
  const { t } = useTranslation('hiring');
  const text = material.content.text;
  const guidance = (
    [
      ['content.concepts', text.concepts],
      ['content.positiveSignals', text.positiveSignals],
      ['content.redFlags', text.redFlags],
      ['technology.context', text.technologyContext],
      ['interviews.selectionNotes', material.rationale],
    ] as const
  ).filter(([, value]) => Boolean(value));
  return (
    <div className="grid min-w-0 gap-5">
      {material.discussionGuide ? (
        <section className="grid gap-3">
          <h3 className="m-0 text-sm font-medium">
            {t(($) => $['interviewPreparation.discussionGuide'])}
          </h3>
          <Markdown>{material.discussionGuide}</Markdown>
        </section>
      ) : (
        <Markdown>{text.prompt}</Markdown>
      )}
      <Accordion multiple>
        {material.discussionGuide && (
          <GuidanceSection value="question" title={t(($) => $['interviews.reusableQuestion'])}>
            <Markdown>{text.prompt}</Markdown>
          </GuidanceSection>
        )}
        {text.followUps && (
          <GuidanceSection value="followUps" title={t(($) => $['content.followUps'])}>
            <Markdown>{text.followUps}</Markdown>
          </GuidanceSection>
        )}
        {guidance.length > 0 && (
          <GuidanceSection value="guidance" title={t(($) => $['interviews.interviewerGuidance'])}>
            {guidance.map(([key, value]) => (
              <div key={key}>
                <h4 className="mb-2 text-sm font-medium">{t(($) => $[key])}</h4>
                <Markdown>{value!}</Markdown>
              </div>
            ))}
          </GuidanceSection>
        )}
        {material.content.criteria.map((reference) => {
          const criterion = session.criteria.find((item) => item.slug === reference.criterionSlug);
          if (!criterion) return null;
          const target = criterion.content.levels.find(
            (level) => level.key === criterion.targetLevelKey,
          );
          return (
            <GuidanceSection
              key={reference.criterionSlug}
              value={`criterion:${reference.criterionSlug}`}
              title={criterion.content.name}
            >
              {target && (
                <p className="m-0 text-sm font-medium">
                  {t(($) => $['interviews.target'])}: {target.label}
                </p>
              )}
              {reference.levelGuidance.map((level) => (
                <div key={level.levelKey} className="grid gap-2">
                  <h4 className="m-0 text-sm font-medium">
                    {criterion.content.levels.find((item) => item.key === level.levelKey)?.label ??
                      level.levelKey}
                  </h4>
                  <Markdown>{level.signals}</Markdown>
                  <Markdown>{level.followUps}</Markdown>
                </div>
              ))}
              <InterviewCriterionDetails criterion={criterion} inline />
            </GuidanceSection>
          );
        })}
      </Accordion>
    </div>
  );
}

function GuidanceSection({
  value,
  title,
  children,
}: {
  value: string;
  title: string;
  children: ReactNode;
}) {
  return (
    <AccordionItem value={value}>
      <AccordionTrigger>{title}</AccordionTrigger>
      <AccordionContent className="grid gap-4">{children}</AccordionContent>
    </AccordionItem>
  );
}
