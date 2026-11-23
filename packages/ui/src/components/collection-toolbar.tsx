import type { ComponentProps } from 'react';
import { cn } from 'cn';

export function CollectionToolbar({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="collection-toolbar"
      className={cn('flex min-w-0 flex-wrap items-center gap-3', className)}
      {...props}
    />
  );
}
