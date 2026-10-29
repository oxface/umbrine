import { useTranslation } from '@umbrine/i18n';
import type { Draft } from '../api';

export function CriterionPreview({ content, context }: { content: Draft; context?: string }) {
  const { t } = useTranslation('hiring');
  return (
    <div className="space-y-4">
      <h3 className="m-0 wrap-break-word text-base font-semibold">
        {content.name || t(($) => $['untitled'])}
      </h3>
      <p className="whitespace-pre-wrap wrap-break-word text-sm">{content.description}</p>
      {context !== undefined && (
        <div>
          <h4 className="text-sm font-medium">{t(($) => $['context'])}</h4>
          <p className="whitespace-pre-wrap wrap-break-word text-sm text-muted-foreground">
            {context}
          </p>
        </div>
      )}
      <dl className="m-0 space-y-3">
        {content.levels.map((level) => (
          <div key={level.key} className="rounded-lg bg-muted/40 p-3">
            <dt className="text-sm font-medium">{level.label}</dt>
            <dd className="m-0 mt-1 whitespace-pre-wrap wrap-break-word text-sm text-muted-foreground">
              {level.description}
            </dd>
          </div>
        ))}
      </dl>
    </div>
  );
}
