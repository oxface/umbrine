import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function ButtonGroup({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      role="group"
      data-slot="button-group"
      className={cn(
        'inline-flex flex-wrap items-center gap-1 rounded-lg border border-border p-1',
        className,
      )}
      {...props}
    />
  );
}
