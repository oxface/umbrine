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
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        const value = new FormData(event.currentTarget).get('slug');
        onSubmit(typeof value === 'string' ? value : '');
      }}
    >
      <label htmlFor="organization-slug">Organization address</label>
      <Input
        id="organization-slug"
        name="slug"
        defaultValue={slug}
        required
        maxLength={63}
        pattern="[a-zA-Z0-9]+(-[a-zA-Z0-9]+)*"
        autoCapitalize="none"
        spellCheck={false}
        aria-describedby="organization-slug-help"
      />
      <p id="organization-slug-help" className="note">
        Use letters, numbers and hyphens. Previous addresses keep working; changing the name leaves
        this address unchanged.
      </p>
      <ErrorMessage error={error} />
      <div className="form-actions">
        <Button type="submit" disabled={pending}>
          {pending ? 'Updating…' : 'Update address'}
        </Button>
        {Boolean(error) && (
          <Button variant="link" type="button" onClick={onRefresh}>
            Refresh details
          </Button>
        )}
      </div>
    </form>
  );
}
