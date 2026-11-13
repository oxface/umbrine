import type { ReactNode } from 'react';
import { Tabs, TabsList, TabsTrigger, TabsContent } from './tabs';
import { useTranslation } from '@umbrine/i18n';

/** Optional route-owned section state; the UI owns neither route parsing nor navigation. */
export type RecordSectionControl = { value: string; onValueChange: (value: string) => void };

export function RecordTabs({
  label,
  items,
  keepMounted = false,
  defaultValue,
  value,
  onValueChange,
  variant = 'line',
}: {
  label: string;
  keepMounted?: boolean;
  defaultValue?: string;
  value?: string;
  onValueChange?: (value: string) => void;
  variant?: 'line' | 'default';
  items: { value: string; label: string; content: ReactNode; count?: number }[];
}) {
  const { t } = useTranslation('common');
  return (
    <Tabs
      value={
        value === undefined || items.some((item) => item.value === value) ? value : items[0]?.value
      }
      onValueChange={(next) => {
        if (typeof next === 'string') onValueChange?.(next);
      }}
      defaultValue={defaultValue ?? items[0]?.value}
      className="min-w-0 gap-6"
    >
      <TabsList
        aria-label={label}
        variant={variant}
        className="w-full max-w-full justify-start overflow-x-auto overflow-y-hidden group-data-[orientation=horizontal]/tabs:h-11"
      >
        {items.map((item) => (
          <TabsTrigger
            key={item.value}
            value={item.value}
            aria-label={item.label}
            aria-description={
              item.count === undefined
                ? undefined
                : t(($) => $['recordTabs.itemCount'], { count: item.count })
            }
            className="min-h-10 shrink-0 flex-none px-4"
          >
            {item.label}
            {item.count !== undefined && (
              <span
                aria-hidden="true"
                className="rounded-full bg-muted px-1.5 text-xs tabular-nums"
              >
                {item.count}
              </span>
            )}
          </TabsTrigger>
        ))}
      </TabsList>
      {items.map((item) => (
        <TabsContent
          keepMounted={keepMounted}
          key={item.value}
          value={item.value}
          className="min-w-0"
        >
          {item.content}
        </TabsContent>
      ))}
    </Tabs>
  );
}
