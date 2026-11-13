import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Building2Icon, Settings2Icon, RefreshCwIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';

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
  const [query, setQuery] = useState<string>();
  const selected = organizations.find((item) => item.slug === currentSlug) ?? null;
  return (
    <div className="w-full sm:max-w-72">
      <Combobox
        items={organizations}
        value={selected}
        inputValue={query ?? selected?.name ?? ''}
        onInputValueChange={(text, details) => {
          if (details.reason === 'input-change') setQuery(text);
        }}
        onOpenChange={(open) => {
          if (!open) setQuery(undefined);
        }}
        itemToStringLabel={(item) => item.name}
        itemToStringValue={(item) => item.slug}
        isItemEqualToValue={(a, b) => a.slug === b.slug}
        onValueChange={(item, details) => {
          if (!item) {
            details.cancel();
            return;
          }
          setQuery(undefined);
          onSelect(item.slug);
        }}
        autoHighlight
      >
        <ComboboxInput
          aria-label={t(($) => $['organizationSwitcher.switchOrganization'])}
          placeholder={t(
            ($) =>
              $[
                pending
                  ? 'organizationSwitcher.loadingOrganizations'
                  : 'organizationSwitcher.chooseOrganization'
              ],
          )}
        >
          <Building2Icon
            aria-hidden="true"
            className="ml-3 size-4 shrink-0 text-muted-foreground order-first"
          />
        </ComboboxInput>
        <ComboboxContent>
          <ComboboxEmpty>
            {t(
              ($) =>
                $[
                  pending
                    ? 'organizationSwitcher.loadingOrganizations'
                    : organizations.length
                      ? 'combobox.noResults'
                      : 'organizationSwitcher.noOrganizationsYet'
                ],
            )}
          </ComboboxEmpty>
          <ComboboxList>
            {(item: (typeof organizations)[number]) => (
              <ComboboxItem key={item.id} value={item}>
                {item.name}
              </ComboboxItem>
            )}
          </ComboboxList>
          <div className="border-t border-border p-1">
            {failed && (
              <Button className="w-full justify-start" variant="outline" onClick={onRetry}>
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['organizationSwitcher.retryLoadingOrganizations'])}
              </Button>
            )}
            <Button className="w-full justify-start" variant="ghost" onClick={onManage}>
              <Settings2Icon aria-hidden="true" />
              {t(($) => $['organizationSwitcher.manageOrganizations'])}
            </Button>
          </div>
        </ComboboxContent>
      </Combobox>
    </div>
  );
}
