import { type ReactNode } from 'react';
import { permissionModuleLabelKeys, permissionSubgroup } from './business-permission-groups';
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
  children?: (permission: Permission) => ReactNode;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  type GroupKey = ReturnType<typeof permissionSubgroup>;
  const groups = new Map<string, Map<GroupKey, Permission[]>>();
  const query = search.trim().toLocaleLowerCase(locale);
  const moduleLabel = (module: string) => {
    const key = permissionModuleLabelKeys.get(module);
    return key ? t(($) => $[key]) : module;
  };
  for (const permission of permissions) {
    const module = permission.key.split('.')[0];
    const subgroup = permissionSubgroup(permission.key);
    const label = [
      moduleLabel(module),
      t(($) => $[subgroup]),
      permissionLabel(permission.key, locale),
    ].join(' ');
    if (!label.toLocaleLowerCase(locale).includes(query)) continue;

    const subgroups = groups.get(module) ?? new Map<GroupKey, Permission[]>();
    groups.set(module, subgroups);
    const items = subgroups.get(subgroup) ?? [];
    subgroups.set(subgroup, items);
    items.push(permission);
  }

  const modules = [...groups].sort(([left], [right]) =>
    moduleLabel(left).localeCompare(moduleLabel(right), locale),
  );
  return (
    <div className="grid gap-6">
      {modules.map(([module, subgroups]) => (
        <section key={module} className="grid gap-3" aria-label={moduleLabel(module)}>
          <h3 className="m-0 border-b border-border pb-2 text-sm font-semibold">
            {moduleLabel(module)}
          </h3>
          <div className="grid items-start gap-3 sm:grid-cols-2">
            {[...subgroups]
              .sort(([left], [right]) =>
                t(($) => $[left]).localeCompare(
                  t(($) => $[right]),
                  locale,
                ),
              )
              .map(([subgroup, items]) =>
                children ? (
                  <fieldset
                    key={subgroup}
                    disabled={disabled}
                    className="min-w-0 space-y-3 rounded-lg border border-border p-3"
                  >
                    <legend className="px-2 text-xs font-medium text-muted-foreground">
                      {t(($) => $[subgroup])}
                    </legend>
                    {items.map(children)}
                  </fieldset>
                ) : (
                  <div key={subgroup} className="min-w-0 space-y-2 px-2 pb-2">
                    <h4 className="m-0 text-xs font-medium text-muted-foreground">
                      {t(($) => $[subgroup])}
                    </h4>
                    <ul className="m-0 list-disc space-y-1.5 pl-4 text-sm marker:text-muted-foreground">
                      {items.map(({ key }) => (
                        <li key={key} className="wrap-break-word">
                          {permissionLabel(key, locale)}
                        </li>
                      ))}
                    </ul>
                  </div>
                ),
              )}
          </div>
        </section>
      ))}
      {groups.size === 0 && (
        <p className="text-sm text-muted-foreground">{t(($) => $['roles.noMatches'])}</p>
      )}
    </div>
  );
}
