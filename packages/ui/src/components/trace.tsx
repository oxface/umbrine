import type { ReactNode } from 'react';
import { ChevronDownIcon } from 'lucide-react';
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from './collapsible';
import { Button } from './button';
export function Trace({ label, children }: { label: string; children: ReactNode }) {
  return (
    <Collapsible data-slot="trace" className="mt-3">
      <CollapsibleTrigger render={<Button variant="outline" size="sm" />}>
        <ChevronDownIcon aria-hidden="true" />
        {label}
      </CollapsibleTrigger>
      <CollapsibleContent className="mt-3 space-y-3 border-t border-border pt-3">
        {children}
      </CollapsibleContent>
    </Collapsible>
  );
}
