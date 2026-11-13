import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function Item({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="item"
      className={cn(
        'flex min-w-0 flex-wrap items-center justify-between gap-3 rounded-lg border border-border p-4',
        className,
      )}
      {...props}
    />
  );
}
export function ItemContent({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="item-content"
      className={cn('min-w-0 flex-1 space-y-1', className)}
      {...props}
    />
  );
}
export function ItemTitle({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="item-title"
      className={cn('wrap-break-word text-sm font-medium', className)}
      {...props}
    />
  );
}
