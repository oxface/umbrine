import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function Marker({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="marker"
      className={cn(
        'flex flex-wrap items-center gap-x-2 gap-y-1 px-1 text-xs text-muted-foreground',
        className,
      )}
      {...props}
    />
  );
}
