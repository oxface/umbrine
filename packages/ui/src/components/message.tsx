import type { ComponentProps } from 'react';
import { cn } from 'cn';
export function Message({
  className,
  align = 'start',
  ...props
}: ComponentProps<'div'> & { align?: 'start' | 'end' }) {
  return (
    <div
      data-slot="message"
      data-align={align}
      className={cn(
        'flex min-w-0',
        align === 'end' ? 'justify-end pl-4' : 'justify-start pr-4',
        className,
      )}
      {...props}
    />
  );
}
export function MessageContent({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="message-content"
      className={cn('min-w-0 max-w-full flex-1 space-y-2 wrap-break-word', className)}
      {...props}
    />
  );
}
export function MessageHeader({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="message-header"
      className={cn('text-xs font-medium text-muted-foreground', className)}
      {...props}
    />
  );
}
export function MessageFooter({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      data-slot="message-footer"
      className={cn('text-xs text-muted-foreground', className)}
      {...props}
    />
  );
}
