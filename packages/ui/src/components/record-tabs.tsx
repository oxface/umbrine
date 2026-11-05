import type { ReactNode } from 'react';
import { Tabs, TabsList, TabsTrigger, TabsContent } from './tabs';

export function RecordTabs({
  label,
  items,
  keepMounted = false,
  defaultValue,
}: {
  label: string;
  keepMounted?: boolean;
  defaultValue?: string;
  items: { value: string; label: string; content: ReactNode }[];
}) {
  return (
    <Tabs defaultValue={defaultValue ?? items[0]?.value} className="min-w-0 gap-6">
      <TabsList
        aria-label={label}
        variant="line"
        className="w-full max-w-full justify-start overflow-x-auto overflow-y-hidden border-b border-border pb-2 group-data-[orientation=horizontal]/tabs:h-12"
      >
        {items.map((item) => (
          <TabsTrigger
            key={item.value}
            value={item.value}
            className="min-h-10 shrink-0 flex-none px-4"
          >
            {item.label}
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
