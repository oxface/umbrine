import { useTranslation } from '@umbrine/i18n';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { Button } from '@umbrine/ui/components/button';

function object(value: unknown): Record<string, unknown> | null {
  return typeof value === 'object' && value !== null ? (value as Record<string, unknown>) : null;
}

// Version-specific payload interpretation stays with Hiring; private chat is never a source.
export function CriterionHistorySnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const revision = object(object(payload)?.Revision);
  const content = object(revision?.Content);
  if (
    !revision ||
    !content ||
    typeof revision.Number !== 'number' ||
    typeof content.Name !== 'string'
  )
    return null;
  return (
    <Collapsible>
      <CollapsibleTrigger render={<Button variant="ghost" size="sm" className="-ml-3" />}>
        {t(($) => $['savedRevision'], {
          number: revision.Number,
          name: content.Name || t(($) => $['untitled']),
        })}
      </CollapsibleTrigger>
      <CollapsibleContent className="space-y-3 rounded-md bg-muted/40 p-3">
        {typeof content.Description === 'string' && (
          <p className="m-0 whitespace-pre-wrap wrap-break-word">{content.Description}</p>
        )}
        {typeof revision.Context === 'string' && (
          <div>
            <h4 className="m-0 text-xs font-medium">{t(($) => $['context'])}</h4>
            <p className="m-0 whitespace-pre-wrap wrap-break-word">{revision.Context}</p>
          </div>
        )}
        {Array.isArray(content.Levels) && (
          <dl className="m-0 space-y-2">
            {content.Levels.map((item: unknown, index: number) => {
              const level = object(item);
              return level &&
                typeof level.Label === 'string' &&
                typeof level.Description === 'string' ? (
                <div key={index}>
                  <dt className="text-xs font-medium">{level.Label}</dt>
                  <dd className="m-0 whitespace-pre-wrap wrap-break-word">{level.Description}</dd>
                </div>
              ) : null;
            })}
          </dl>
        )}
      </CollapsibleContent>
    </Collapsible>
  );
}
