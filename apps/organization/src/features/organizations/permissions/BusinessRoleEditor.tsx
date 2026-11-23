import { SaveIcon } from 'lucide-react';
import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { permissionLabel } from '@umbrine/api-client';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
  SheetFooter,
} from '@umbrine/ui/components/sheet';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api, type Role, type GrantAdministration } from '../api';
import { BusinessPermissionGroups } from './BusinessPermissionGroups';

export function BusinessRoleEditor({
  organizationSlug,
  role,
  definitions,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  role: Role | null;
  definitions: GrantAdministration['permissions'];
  onClose: () => void;
  onSaved: (role: Role) => Promise<void>;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const [name, setName] = useState(role?.name ?? '');
  const [permissions, setPermissions] = useState(role?.permissions ?? []);
  const [isActive, setIsActive] = useState(role?.isActive ?? true);
  const [search, setSearch] = useState('');
  const dirty =
    name !== (role?.name ?? '') ||
    isActive !== (role?.isActive ?? true) ||
    [...permissions].sort().join('\n') !== [...(role?.permissions ?? [])].sort().join('\n');
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      role
        ? api.updateRole(organizationSlug, role.slug, {
            name,
            permissions,
            isActive,
            expectedVersion: role.version,
          })
        : api.createRole(organizationSlug, { name, permissions }),
    onSuccess: onSaved,
  });
  useUnsavedChanges(dirty || save.isPending);
  const { confirm } = useUnsavedChangesController();

  return (
    <>
      <Sheet
        open
        onOpenChange={async (open) => {
          if (!open && !save.isPending && (await confirm())) onClose();
        }}
      >
        <SheetContent
          side="responsive"
          className="sm:data-[side=responsive]:w-[min(60rem,calc(100vw-2rem))]"
        >
          <SheetHeader className="pr-12">
            <SheetTitle>{t(($) => $[role ? 'roles.edit' : 'roles.new'])}</SheetTitle>
            <SheetDescription>{t(($) => $['roles.editorDescription'])}</SheetDescription>
          </SheetHeader>
          <form
            className="flex min-h-0 flex-1 flex-col"
            onSubmit={(event) => {
              event.preventDefault();
              save.mutate();
            }}
          >
            <div className="min-h-0 flex-1 space-y-5 overflow-y-auto px-4 pb-4">
              <div className="space-y-2">
                <label htmlFor="role-name">{t(($) => $['roles.name'])}</label>
                <Input
                  id="role-name"
                  maxLength={100}
                  value={name}
                  disabled={save.isPending}
                  onChange={(e) => setName(e.currentTarget.value)}
                />
              </div>
              {role && (
                <label className="flex items-center gap-2.5">
                  <Checkbox
                    checked={isActive}
                    disabled={save.isPending}
                    onCheckedChange={setIsActive}
                  />
                  {t(($) => $['roles.active'])}
                </label>
              )}
              <div className="space-y-3">
                <label htmlFor="role-permissions-search">{t(($) => $['roles.permissions'])}</label>
                <Input
                  id="role-permissions-search"
                  placeholder={t(($) => $['roles.searchPermissions'])}
                  value={search}
                  onChange={(e) => setSearch(e.currentTarget.value)}
                />
                <BusinessPermissionGroups
                  permissions={definitions}
                  search={search}
                  disabled={save.isPending}
                >
                  {(item) => (
                    <label key={item.key} className="flex items-start gap-2.5">
                      <Checkbox
                        className="mt-0.5"
                        checked={permissions.includes(item.key)}
                        onCheckedChange={(checked) =>
                          setPermissions((current) =>
                            checked
                              ? [...current, item.key]
                              : current.filter((x) => x !== item.key),
                          )
                        }
                      />
                      <span className="min-w-0 wrap-break-word">
                        {permissionLabel(item.key, locale)}
                      </span>
                    </label>
                  )}
                </BusinessPermissionGroups>
              </div>
              <ErrorMessage error={save.error} />
            </div>
            <SheetFooter>
              <Button type="submit" disabled={!name.trim() || !dirty || save.isPending}>
                <SaveIcon aria-hidden="true" />
                {t(($) => $[save.isPending ? 'roles.saving' : 'roles.save'])}
              </Button>
            </SheetFooter>
          </form>
        </SheetContent>
      </Sheet>
    </>
  );
}
