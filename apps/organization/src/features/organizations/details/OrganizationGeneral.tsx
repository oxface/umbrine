import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useTranslation } from '@umbrine/i18n';
import { ApiError } from '../api';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import { OrganizationAddressForm } from './OrganizationAddressForm';
import type { useOrganization } from './useOrganization';

export function OrganizationGeneral({ state }: { state: ReturnType<typeof useOrganization> }) {
  const { t } = useTranslation('organization');

  const { organization, rename, changeSlug } = state;
  const data = organization.data!;
  const [saved, setSaved] = useState(data);
  const [name, setName] = useState(data.name);
  const [reloading, setReloading] = useState(false);
  const pending = rename.isPending || reloading;
  const { confirm } = useUnsavedChangesController();
  const dirty = name !== saved.name;
  if (
    BigInt(data.version) >= BigInt(saved.version) &&
    data !== saved &&
    !dirty &&
    !pending &&
    !rename.error
  ) {
    setSaved(data);
    setName(data.name);
  }
  useUnsavedChanges(data.canAdminister && (dirty || pending));
  return (
    <Card>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">
          {t(($) => $['organizationGeneral.organizationDetails'])}
        </h2>
        <CardDescription>
          {t(($) => $['organizationGeneral.theNameAndPublicAddressForThisWorkspace'])}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-8">
        {data.canAdminister ? (
          <>
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                if (pending) return;
                const name = new FormData(event.currentTarget).get('name');
                rename.mutate(
                  {
                    name: typeof name === 'string' ? name : '',
                    expectedVersion: saved.version,
                  },
                  {
                    onSuccess: (result) => {
                      setSaved(result);
                      setName(result.name);
                    },
                  },
                );
              }}
            >
              <div className="space-y-2">
                <label htmlFor="name">{t(($) => $['organizationGeneral.organizationName'])}</label>
                <Input
                  id="name"
                  name="name"
                  value={name}
                  onChange={(event) => setName(event.currentTarget.value)}
                  disabled={pending}
                  required
                  maxLength={200}
                />
              </div>
              <ErrorMessage error={rename.error} />
              <div className="flex flex-wrap items-center gap-3">
                <Button type="submit" disabled={pending}>
                  <SaveIcon aria-hidden="true" />
                  {rename.isPending
                    ? t(($) => $['organizationGeneral.saving'])
                    : t(($) => $['organizationGeneral.saveChanges'])}
                </Button>
                {rename.error instanceof ApiError && rename.error.status === 409 && (
                  <Button
                    variant="outline"
                    type="button"
                    disabled={pending}
                    onClick={async () => {
                      if (pending || !(await confirm())) return;
                      setReloading(true);
                      try {
                        const result = await organization.refetch();
                        if (result.data && !result.error) {
                          setSaved(result.data);
                          setName(result.data.name);
                          rename.reset();
                        }
                      } finally {
                        setReloading(false);
                      }
                    }}
                  >
                    <RefreshCwIcon aria-hidden="true" />
                    {t(($) => $['organizationGeneral.refreshDetails'])}
                  </Button>
                )}
                {rename.isSuccess && (
                  <span role="status" className="text-xs text-muted-foreground">
                    {t(($) => $['organizationGeneral.changesSaved'])}
                  </span>
                )}
              </div>
            </form>
            <div className="border-t border-border pt-6">
              <OrganizationAddressForm
                key={`address:${data.id}`}
                slug={data.slug}
                version={data.version}
                pending={changeSlug.isPending}
                error={changeSlug.error}
                onSubmit={(body) => changeSlug.mutateAsync(body)}
                onRefresh={async () => {
                  const result = await organization.refetch();
                  if (result.error || !result.data) return;
                  changeSlug.reset();
                  return { slug: result.data.slug, version: result.data.version };
                }}
              />
            </div>
          </>
        ) : (
          <p className="m-0">{data.name}</p>
        )}
      </CardContent>
    </Card>
  );
}
