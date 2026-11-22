import { type ReactNode } from 'react';
import { permissionSubgroup } from './business-permission-groups';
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
  const groups: Record<
    string,
    Partial<Record<ReturnType<typeof permissionSubgroup>, Permission[]>>
  > = {};
  const query = search.trim().toLocaleLowerCase(locale);
  const portalLabel = (portal: string) =>
    portal === 'hiring'
      ? t(($) => $['roles.moduleHiring'])
      : portal === 'personnel'
        ? t(($) => $['roles.modulePersonnel'])
        : portal === 'handbook'
          ? t(($) => $['roles.moduleHandbook'])
          : portal;
  for (const permission of permissions) {
    const portal = permission.key.split('.')[0];
    const subgroup = permissionSubgroup(permission.key);
    const label = [
      portalLabel(portal),
      t(($) => $[subgroup]),
      permissionLabel(permission.key, locale),
    ].join(' ');
    if (!label.toLocaleLowerCase(locale).includes(query)) continue;
    const subgroups = (groups[portal] ??= {});
    (subgroups[subgroup] ??= []).push(permission);
  }

  return (
    <div className="grid gap-6">
      {Object.entries(groups).map(([portal, subgroups]) => (
        <section key={portal} className="grid gap-3" aria-label={portalLabel(portal)}>
          <h3 className="m-0 text-sm font-semibold">{portalLabel(portal)}</h3>
          <div className="grid gap-3 sm:grid-cols-2">
            {Object.entries(subgroups).map(([subgroup, items]) => (
              <fieldset
                key={subgroup}
                disabled={disabled}
                className="min-w-0 space-y-3 rounded-lg border border-border p-4"
              >
                <legend className="px-2 text-xs font-medium text-muted-foreground">
                  {t(($) => $[subgroup as ReturnType<typeof permissionSubgroup>])}
                </legend>
                {items?.map(children)}
              </fieldset>
            ))}
          </div>
        </section>
      ))}
      {Object.keys(groups).length === 0 && (
        <p className="text-sm text-muted-foreground">{t(($) => $['roles.noMatches'])}</p>
      )}
    </div>
  );
}
