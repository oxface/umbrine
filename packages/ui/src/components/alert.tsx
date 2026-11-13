import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function Alert({
  className,
  variant = 'default',
  ...props
}: ComponentProps<'div'> & { variant?: 'default' | 'destructive' }) {
  return (
    <div
      data-slot="alert"
      role="alert"
      className={cn(
        'rounded-lg border border-border bg-card p-4 text-sm',
        variant === 'destructive' && 'border-destructive/30 bg-destructive/5 text-destructive',
        className,
      )}
      {...props}
    />
  );
}
export function AlertTitle({ className, ...props }: ComponentProps<'div'>) {
  return <div data-slot="alert-title" className={cn('mb-1 font-medium', className)} {...props} />;
}
export function AlertDescription({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div data-slot="alert-description" className={cn('text-sm [&_p]:m-0', className)} {...props} />
  );
}
