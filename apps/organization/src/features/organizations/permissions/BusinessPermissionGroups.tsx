import { type ReactNode } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { permissionLabel } from '@umbrine/api-client';
import { type GrantAdministration } from '../api';

type Permission = GrantAdministration['permissions'][number];

export function BusinessPermissionGroups({
  permissions,
  search = '',
  disabled = false,
  children,
}: {
  permissions: GrantAdministration['permissions'];
  search?: string;
  disabled?: boolean;
  children: (permission: Permission) => ReactNode;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const groups: Record<string, Permission[]> = {};
  const query = search.trim().toLocaleLowerCase(locale);
  for (const permission of permissions) {
    if (!permissionLabel(permission.key, locale).toLocaleLowerCase(locale).includes(query))
      continue;
    const module = permission.key.split('.')[0];
    (groups[module] ??= []).push(permission);
  }

  return (
    <div className="grid gap-4">
      {Object.entries(groups).map(([module, items]) => (
        <fieldset
          key={module}
          disabled={disabled}
          className="min-w-0 space-y-3 rounded-lg border border-border p-4"
        >
          <legend className="px-2 text-xs font-medium uppercase tracking-wide">
            {module === 'personnel'
              ? t(($) => $['roles.modulePersonnel'])
              : module === 'hiring'
                ? t(($) => $['roles.moduleHiring'])
                : module}
          </legend>
          {items.map(children)}
        </fieldset>
      ))}
      {Object.keys(groups).length === 0 && (
        <p className="text-sm text-muted-foreground">{t(($) => $['roles.noMatches'])}</p>
      )}
    </div>
  );
}
