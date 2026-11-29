import { SaveIcon } from 'lucide-react';
import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { permissionLabel } from '@umbrine/api-client';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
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

function formValues(role: Role | null) {
  return {
    name: role?.name ?? '',
    permissions: [...(role?.permissions ?? [])].sort(),
    isActive: role?.isActive ?? true,
  };
}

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
  const [search, setSearch] = useState('');
  const form = useForm({
    defaultValues: formValues(role),
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        // Preserve the role's fields and permission selection beside the refusal.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  const name = useSelector(form.store, (state) => state.values.name);
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (value: ReturnType<typeof formValues>) =>
      role
        ? api.updateRole(organizationSlug, role.slug, {
            ...value,
            name: value.name.trim(),
            expectedVersion: role.version,
          })
        : api.createRole(organizationSlug, {
            name: value.name.trim(),
            permissions: value.permissions,
          }),
    onSuccess: async (result) => {
      form.reset(formValues(result));
      await onSaved(result);
    },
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
              if (!save.isPending && dirty) void form.handleSubmit();
            }}
          >
            <div className="min-h-0 flex-1 space-y-5 overflow-y-auto px-4 pb-4">
              <form.Field
                name="name"
                validators={{
                  onSubmit: ({ value }) =>
                    value.trim() ? undefined : t(($) => $['roles.nameRequired']),
                }}
              >
                {(field) => (
                  <FormTextField
                    field={field}
                    label={t(($) => $['roles.name'])}
                    maxLength={100}
                    disabled={save.isPending}
                  />
                )}
              </form.Field>
              {role && (
                <form.Field name="isActive">
                  {(field) => (
                    <label className="flex items-center gap-2.5">
                      <Checkbox
                        checked={field.state.value}
                        disabled={save.isPending}
                        onCheckedChange={field.handleChange}
                        onBlur={field.handleBlur}
                      />
                      {t(($) => $['roles.active'])}
                    </label>
                  )}
                </form.Field>
              )}
              <div className="space-y-3">
                <label htmlFor="role-permissions-search">{t(($) => $['roles.permissions'])}</label>
                <Input
                  id="role-permissions-search"
                  placeholder={t(($) => $['roles.searchPermissions'])}
                  value={search}
                  onChange={(e) => setSearch(e.currentTarget.value)}
                />
                <form.Field name="permissions">
                  {(field) => (
                    <BusinessPermissionGroups
                      permissions={definitions}
                      search={search}
                      disabled={save.isPending}
                    >
                      {(item) => (
                        <label key={item.key} className="flex items-start gap-2.5">
                          <Checkbox
                            className="mt-0.5"
                            checked={field.state.value.includes(item.key)}
                            disabled={save.isPending}
                            onCheckedChange={(checked) =>
                              field.handleChange((current) =>
                                checked
                                  ? [...current, item.key].sort()
                                  : current.filter((key) => key !== item.key),
                              )
                            }
                            onBlur={field.handleBlur}
                          />
                          <span className="min-w-0 wrap-break-word">
                            {permissionLabel(item.key, locale)}
                          </span>
                        </label>
                      )}
                    </BusinessPermissionGroups>
                  )}
                </form.Field>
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
