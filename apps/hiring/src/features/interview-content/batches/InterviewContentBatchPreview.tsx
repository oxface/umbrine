import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { InterviewContentPreview } from '../InterviewContentPreview';
import type { Batch } from '../api';

export function InterviewContentBatchPreview({
  organizationSlug,
  proposal,
  selected,
  onToggle,
  disabled = false,
}: {
  organizationSlug: string;
  proposal: NonNullable<Batch['proposal']>;
  selected?: number[];
  onToggle?: (index: number, checked: boolean) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid gap-4">
      {proposal.items.map((item, index) => (
        <section className="grid min-w-0 gap-3 rounded-lg border border-border p-4" key={index}>
          {onToggle && (
            <label className="flex items-start gap-3">
              <Checkbox
                checked={selected?.includes(index) ?? false}
                disabled={disabled}
                onCheckedChange={(checked) => onToggle(index, checked)}
              />
              <span className="text-sm font-medium">
                {t(($) => $['content.createSelectedDraft'])}: {item.text.name}
              </span>
            </label>
          )}
          {!onToggle && <h3 className="m-0 text-sm font-semibold">{item.text.name}</h3>}
          <p className="m-0 whitespace-pre-wrap text-sm">{item.text.prompt}</p>
          <Collapsible>
            <CollapsibleTrigger render={<Button variant="ghost" size="sm" />}>
              {t(($) => $['types.preview'])}
            </CollapsibleTrigger>
            <CollapsibleContent className="pt-4">
              <InterviewContentPreview
                content={item.text}
                criteria={item.criteria}
                organizationSlug={organizationSlug}
              />
            </CollapsibleContent>
          </Collapsible>
        </section>
      ))}
    </div>
  );
}
