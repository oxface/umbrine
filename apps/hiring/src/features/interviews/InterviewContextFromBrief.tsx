import { CheckIcon } from 'lucide-react';
import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Markdown } from '@umbrine/ui/components/markdown';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from '@umbrine/ui/components/sheet';
import { briefApi, type CandidateBrief } from '../considerations/brief/api';
import { interviewReferenceFromBrief } from './interview-reference';

export function InterviewContextFromBrief({
  organizationSlug,
  considerationSlug,
  disabled,
  onUse,
}: {
  organizationSlug: string;
  considerationSlug: string;
  disabled: boolean;
  onUse: (text: string) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [open, setOpen] = useState(false);
  const query = useQuery({
    queryKey: ['candidate-brief', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => briefApi.get(organizationSlug, considerationSlug),
    enabled: open,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetTrigger
        render={<Button variant="outline" className="justify-self-start" disabled={disabled} />}
      >
        {t(($) => $['interviews.prepareReference'])}
      </SheetTrigger>
      <SheetContent
        side="responsive"
        className="h-[90dvh] sm:data-[side=responsive]:w-[min(34rem,90vw)]"
      >
        <SheetHeader>
          <SheetTitle>{t(($) => $['interviews.prepareReference'])}</SheetTitle>
          <SheetDescription>{t(($) => $['interviews.reviewReferenceHelp'])}</SheetDescription>
        </SheetHeader>
        <QueryContent state={query} loading={t(($) => $['brief.loading'])}>
          {(brief) => (
            <ReferenceSelection
              key={`${brief.considerationSlug}:${brief.version}`}
              brief={brief}
              onUse={(text) => {
                onUse(text);
                setOpen(false);
              }}
            />
          )}
        </QueryContent>
      </SheetContent>
    </Sheet>
  );
}

function ReferenceSelection({
  brief,
  onUse,
}: {
  brief: CandidateBrief;
  onUse: (text: string) => void;
}) {
  const { t } = useTranslation('hiring');
  const [summary, setSummary] = useState(true);
  const [criterionSlugs, setCriterionSlugs] = useState<string[]>([]);
  const text = interviewReferenceFromBrief(
    brief,
    { summary, criterionSlugs },
    {
      summary: t(($) => $['brief.summary']),
      evidence: t(($) => $['brief.evidence']),
      verify: t(($) => $['brief.verify']),
      warnings: t(($) => $['brief.warnings']),
    },
  );
  return (
    <>
      <div className="grid min-h-0 flex-1 gap-5 overflow-y-auto p-4 pt-0">
        {brief.isSourceChanged && (
          <p role="status" className="m-0 text-sm text-destructive">
            {t(($) => $['brief.stale'])}
          </p>
        )}
        <label className="flex items-start gap-3 text-sm">
          <Checkbox
            id="interview-reference-summary"
            checked={summary}
            onCheckedChange={(checked) => setSummary(Boolean(checked))}
          />
          <span>{t(($) => $['brief.summary'])}</span>
        </label>
        {brief.content.findings.map((finding, index) => (
          <label className="flex items-start gap-3 text-sm" key={finding.criterionSlug}>
            <Checkbox
              id={`interview-reference-finding-${index}`}
              checked={criterionSlugs.includes(finding.criterionSlug)}
              onCheckedChange={(checked) =>
                setCriterionSlugs((values) =>
                  checked
                    ? [...values, finding.criterionSlug]
                    : values.filter((value) => value !== finding.criterionSlug),
                )
              }
            />
            <span>
              {brief.opening.source.criteria.find(
                (criterion) => criterion.criterionSlug === finding.criterionSlug,
              )?.content.name ?? finding.criterionSlug}
            </span>
          </label>
        ))}
        <section
          className="rounded-lg border border-border p-4"
          aria-label={t(($) => $['interviews.referencePreview'])}
        >
          {text ? (
            <Markdown>{text}</Markdown>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['interviews.noBriefSelection'])}
            </p>
          )}
        </section>
      </div>
      <SheetFooter>
        <p className="m-0 text-xs text-muted-foreground">
          {t(($) => $['interviews.replaceReferenceHelp'])}
        </p>
        {text.length > 128000 && (
          <p role="status" className="m-0 text-sm text-destructive">
            {t(($) => $['interviews.referenceTooLong'])}
          </p>
        )}
        <Button disabled={!text.trim() || text.length > 128000} onClick={() => onUse(text)}>
          <CheckIcon aria-hidden="true" />
          {t(($) => $['interviews.useReference'])}
        </Button>
      </SheetFooter>
    </>
  );
}
