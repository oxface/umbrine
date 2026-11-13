import type { ComponentProps } from 'react';
import { ChevronRightIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { cn } from 'cn';
export function Breadcrumb(props: ComponentProps<'nav'>) {
  const { t } = useTranslation('common');
  return <nav aria-label={t(($) => $['breadcrumb.label'])} {...props} />;
}
export function BreadcrumbList({ className, ...props }: ComponentProps<'ol'>) {
  return (
    <ol
      className={cn(
        'm-0 flex min-w-0 list-none flex-wrap items-center gap-x-2 gap-y-1 p-0 text-sm text-muted-foreground',
        className,
      )}
      {...props}
    />
  );
}
export function BreadcrumbItem({ className, ...props }: ComponentProps<'li'>) {
  return (
    <li
      className={cn(
        'min-w-0 wrap-break-word [&_a]:underline-offset-4 [&_a]:hover:underline',
        className,
      )}
      {...props}
    />
  );
}
export function BreadcrumbSeparator() {
  return (
    <li aria-hidden="true">
      <ChevronRightIcon className="size-3.5" />
    </li>
  );
}
export function BreadcrumbPage(props: ComponentProps<'span'>) {
  return <span aria-current="page" className="font-medium text-foreground" {...props} />;
}
