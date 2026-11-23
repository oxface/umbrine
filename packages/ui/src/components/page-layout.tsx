import type { ComponentProps } from 'react';
import { cn } from 'cn';

export function PageLayout({ className, ...props }: ComponentProps<'div'>) {
  return (
    <div
      className={cn('grid min-w-0 grid-cols-[minmax(0,1fr)] content-start gap-6', className)}
      {...props}
    />
  );
}
