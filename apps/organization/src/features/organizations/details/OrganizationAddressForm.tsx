import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function OrganizationAddressForm({
  slug,
  pending,
  error,
  onSubmit,
  onRefresh,
}: {
  slug: string;
  pending: boolean;
  error: Error | null;
  onSubmit: (slug: string) => void;
  onRefresh: () => void;
}) {
  const { t } = useTranslation('organization');
  const [value, setValue] = useState(slug);
  useUnsavedChanges(value !== slug);

  return (
    <form
      className="space-y-4"
      onSubmit={(event) => {
        event.preventDefault();
        const value = new FormData(event.currentTarget).get('slug');
        onSubmit(typeof value === 'string' ? value : '');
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
          disabled={pending}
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
        <Button type="submit" disabled={pending}>
          <SaveIcon aria-hidden="true" />
          {pending
            ? t(($) => $['organizationAddressForm.updating'])
            : t(($) => $['organizationAddressForm.updateAddress'])}
        </Button>
        {Boolean(error) && (
          <Button variant="link" type="button" onClick={onRefresh}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['organizationAddressForm.refreshDetails'])}
          </Button>
        )}
      </div>
    </form>
  );
}
