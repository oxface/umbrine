import type { ComponentProps } from 'react';
import { cn } from 'cn';

export function Empty({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="empty"
      className={cn(
        'flex min-w-0 flex-col items-center justify-center gap-3 p-8 text-center',
        className,
      )}
      {...props}
    />
  );
}
export function EmptyHeader({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div data-slot="empty-header" className={cn('grid max-w-sm gap-1.5', className)} {...props} />
  );
}
export function EmptyTitle({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="empty-title"
      className={cn('text-sm font-medium text-foreground', className)}
      {...props}
    />
  );
}
export function EmptyDescription({ className, ...props }: ComponentProps<'p'>) {
  return (
    <p
      data-slot="empty-description"
      className={cn('m-0 text-sm text-muted-foreground', className)}
      {...props}
    />
  );
}
export function EmptyContent({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="empty-content"
      className={cn('flex max-w-sm flex-wrap justify-center gap-2', className)}
      {...props}
    />
  );
}
