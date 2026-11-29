import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function OrganizationAddressForm({
  slug,
  version,
  pending,
  error,
  onSubmit,
  onRefresh,
}: {
  slug: string;
  version: number | string;
  pending: boolean;
  error: Error | null;
  onSubmit: (body: {
    slug: string;
    expectedVersion: number | string;
  }) => Promise<{ slug: string; version: number | string }>;
  onRefresh: () => Promise<{ slug: string; version: number | string } | undefined>;
}) {
  const { t } = useTranslation('organization');
  const [saved, setSaved] = useState({ slug, version });
  const [value, setValue] = useState(slug);
  const [reloading, setReloading] = useState(false);
  const busy = pending || reloading;
  const { confirm } = useUnsavedChangesController();
  const dirty = value !== saved.slug;
  if (
    BigInt(version) >= BigInt(saved.version) &&
    version !== saved.version &&
    !error &&
    !dirty &&
    !busy
  ) {
    setSaved({ slug, version });
    setValue(slug);
  }
  useUnsavedChanges(dirty || busy);

  return (
    <form
      className="space-y-4"
      onSubmit={async (event) => {
        event.preventDefault();
        if (busy) return;
        const input = new FormData(event.currentTarget).get('slug');
        const submitted = typeof input === 'string' ? input : '';
        try {
          const result = await onSubmit({ slug: submitted, expectedVersion: saved.version });
          setSaved(result);
          setValue((current) => (current === submitted ? result.slug : current));
        } catch {
          // Retain the address and its original version for correction or explicit reload.
        }
      }}
    >
      <div className="space-y-2">
        <label htmlFor="organization-slug">
          {t(($) => $['organizationAddressForm.organizationAddress'])}
        </label>
        <Input
          id="organization-slug"
          name="slug"
          value={value}
          onChange={(event) => setValue(event.currentTarget.value)}
          disabled={busy}
          required
          maxLength={63}
          pattern="[a-zA-Z0-9]+(-[a-zA-Z0-9]+)*"
          autoCapitalize="none"
          spellCheck={false}
          aria-describedby="organization-slug-help"
        />
        <p
          id="organization-slug-help"
          className="m-0 text-xs leading-relaxed text-muted-foreground"
        >
          {t(($) => $['organizationAddressForm.useLettersNumbersAndHyphensPreviousAddressesKeep'])}
        </p>
      </div>
      <ErrorMessage error={error} />
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" disabled={busy}>
          <SaveIcon aria-hidden="true" />
          {pending
            ? t(($) => $['organizationAddressForm.updating'])
            : t(($) => $['organizationAddressForm.updateAddress'])}
        </Button>
        {Boolean(error) && (
          <Button
            variant="link"
            type="button"
            disabled={busy}
            onClick={async () => {
              if (busy || !(await confirm())) return;
              setReloading(true);
              try {
                const result = await onRefresh();
                if (result) {
                  setSaved(result);
                  setValue(result.slug);
                }
              } finally {
                setReloading(false);
              }
            }}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['organizationAddressForm.refreshDetails'])}
          </Button>
        )}
      </div>
    </form>
  );
}
