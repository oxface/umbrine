import { useState, type ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RevisionSelector } from './RevisionSelector';
export function FrameworkRevisions<C extends { name: string; description: string }>({
  revisions,
  queryKey,
  load,
  render,
}: {
  revisions: (number | string)[];
  queryKey: string[];
  load: (number: number) => Promise<{ number: number | string; content: C }>;
  render: (content: C) => ReactNode;
}) {
  const { t } = useTranslation('growth');
  const [selected, setSelected] = useState<number | undefined>(
    revisions[0] === undefined ? undefined : Number(revisions[0]),
  );
  const revision = selected ?? (revisions[0] === undefined ? undefined : Number(revisions[0]));
  const query = useQuery({
    queryKey: [...queryKey, revision],
    queryFn: () => load(revision!),
    enabled: revision !== undefined,
    meta: { errorDisplay: 'inline' },
  });
  if (!revisions.length) return <p className="text-sm">{t(($) => $.unpublished)}</p>;
  return (
    <div className="grid gap-6">
      <RevisionSelector
        revisions={revisions.map(Number)}
        selected={revision}
        onChange={(value) => setSelected(value ?? Number(revisions[0]))}
      />
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(record) => (
          <Card className="min-w-0">
            <CardHeader>
              <h2 className="m-0 text-base font-semibold wrap-break-word">
                {record.content.name} · {t(($) => $.revision, { number: record.number })}
              </h2>
            </CardHeader>
            <CardContent className="grid gap-6">
              <TextField
                label={t(($) => $.description)}
                rows={4}
                value={record.content.description}
                onChange={() => {}}
                disabled
              />
              {render(record.content)}
            </CardContent>
          </Card>
        )}
      </QueryContent>
    </div>
  );
}
