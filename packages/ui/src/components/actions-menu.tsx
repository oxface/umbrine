import type { ReactNode } from 'react';
import { MoreHorizontalIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from './button';
import { DropdownMenu, DropdownMenuTrigger, DropdownMenuContent } from './dropdown-menu';

/** Secondary commands; keep the surface's primary action outside this menu. */
export function ActionsMenu({
  children,
  label,
  recordName,
  disabled = false,
  size = 'default',
}: {
  children: ReactNode;
  label?: string;
  recordName?: string;
  disabled?: boolean;
  size?: 'default' | 'sm';
}) {
  const { t } = useTranslation('common');
  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={
          <Button
            variant="outline"
            size={size === 'sm' ? 'icon-sm' : 'icon'}
            className={size === 'default' ? 'size-11' : undefined}
            aria-label={
              label ??
              (recordName
                ? t(($) => $['actions.moreFor'], { name: recordName })
                : t(($) => $['actions.more']))
            }
            disabled={disabled}
          />
        }
      >
        <MoreHorizontalIcon aria-hidden="true" />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">{children}</DropdownMenuContent>
    </DropdownMenu>
  );
}
