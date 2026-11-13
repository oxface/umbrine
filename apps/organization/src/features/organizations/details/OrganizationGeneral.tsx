import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useTranslation } from '@umbrine/i18n';
import { ApiError } from '../api';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import { OrganizationAddressForm } from './OrganizationAddressForm';
import type { useOrganization } from './useOrganization';

export function OrganizationGeneral({
  organizationSlug,
  state,
}: {
  organizationSlug: string;
  state: ReturnType<typeof useOrganization>;
}) {
  const { t } = useTranslation('organization');

  const { organization, rename, changeSlug } = state;
  const data = organization.data!;
  const [name, setName] = useState(data.name);
  useUnsavedChanges(data.canAdminister && (name !== data.name || rename.isPending));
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
              key={`${organizationSlug}:${data.version}`}
              onSubmit={(event) => {
                event.preventDefault();
                const name = new FormData(event.currentTarget).get('name');
                rename.mutate(typeof name === 'string' ? name : '');
              }}
            >
              <div className="space-y-2">
                <label htmlFor="name">{t(($) => $['organizationGeneral.organizationName'])}</label>
                <Input
                  id="name"
                  name="name"
                  value={name}
                  onChange={(event) => setName(event.currentTarget.value)}
                  disabled={rename.isPending}
                  required
                  maxLength={200}
                />
              </div>
              <ErrorMessage error={rename.error} />
              <div className="flex flex-wrap items-center gap-3">
                <Button type="submit" disabled={rename.isPending}>
                  <SaveIcon aria-hidden="true" />
                  {rename.isPending
                    ? t(($) => $['organizationGeneral.saving'])
                    : t(($) => $['organizationGeneral.saveChanges'])}
                </Button>
                {rename.error instanceof ApiError && rename.error.status === 409 && (
                  <Button variant="outline" type="button" onClick={() => organization.refetch()}>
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
                key={`address:${data.id}:${data.version}`}
                slug={data.slug}
                pending={changeSlug.isPending}
                error={changeSlug.error}
                onSubmit={(slug) => changeSlug.mutate(slug)}
                onRefresh={() => organization.refetch()}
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
