import { useTranslation } from '@umbrine/i18n';
import { Building2Icon, CheckIcon, ChevronsUpDownIcon, Settings2Icon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuItem,
  DropdownMenuSeparator,
} from '@umbrine/ui/components/dropdown-menu';

export function OrganizationSwitcher({
  organizations,
  currentSlug,
  pending,
  failed,
  onRetry,
  onSelect,
  onManage,
}: {
  organizations: { id: string; slug: string; name: string }[];
  currentSlug?: string;
  pending: boolean;
  failed: boolean;
  onRetry: () => void;
  onSelect: (slug: string) => void;
  onManage: () => void;
}) {
  const { t } = useTranslation('common');

  const selected = organizations.find((item) => item.slug === currentSlug);

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        aria-label={t(($) => $['organizationSwitcher.switchOrganization'])}
        render={<Button variant="outline" className="w-full justify-start gap-2 sm:max-w-72" />}
      >
        <Building2Icon aria-hidden="true" className="shrink-0" />
        <span className="min-w-0 flex-1 truncate text-left">
          {selected?.name ??
            (pending
              ? t(($) => $['organizationSwitcher.loadingOrganizations'])
              : t(($) => $['organizationSwitcher.chooseOrganization']))}
        </span>
        <ChevronsUpDownIcon aria-hidden="true" className="size-4 shrink-0 text-muted-foreground" />
      </DropdownMenuTrigger>
      <DropdownMenuContent className="w-80 max-w-[calc(100vw-2rem)]" align="start" sideOffset={8}>
        <DropdownMenuGroup>
          <DropdownMenuLabel className="px-3 py-2">
            {t(($) => $['organizationSwitcher.organizations'])}
          </DropdownMenuLabel>
          {organizations.map((item) => (
            <DropdownMenuItem
              key={item.id}
              onClick={() => onSelect(item.slug)}
              className="min-h-11 gap-3 px-3 py-2"
            >
              <span className="min-w-0 flex-1 wrap-break-word">{item.name}</span>
              {item.slug === currentSlug && (
                <CheckIcon
                  aria-label={t(($) => $['organizationSwitcher.selected'])}
                  className="size-4"
                />
              )}
            </DropdownMenuItem>
          ))}
          {failed && (
            <DropdownMenuItem className="min-h-11 px-3" onClick={onRetry}>
              {t(($) => $['organizationSwitcher.retryLoadingOrganizations'])}
            </DropdownMenuItem>
          )}
          {!pending && !failed && !organizations.length && (
            <DropdownMenuItem disabled className="px-3 py-2">
              {t(($) => $['organizationSwitcher.noOrganizationsYet'])}
            </DropdownMenuItem>
          )}
          <DropdownMenuSeparator />
          <DropdownMenuItem className="min-h-11 gap-3 px-3 py-2" onClick={onManage}>
            <Settings2Icon aria-hidden="true" />{' '}
            {t(($) => $['organizationSwitcher.manageOrganizations'])}
          </DropdownMenuItem>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
