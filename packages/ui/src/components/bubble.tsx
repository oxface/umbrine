import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function Bubble({
  className,
  variant = 'default',
  ...props
}: ComponentProps<'div'> & { variant?: 'default' | 'outline' }) {
  return (
    <div
      data-slot="bubble"
      className={cn(
        'min-w-0 rounded-xl p-3',
        variant === 'outline' ? 'border border-border' : 'bg-muted',
        className,
      )}
      {...props}
    />
  );
}
