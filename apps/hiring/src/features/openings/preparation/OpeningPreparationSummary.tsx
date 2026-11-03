import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useOpeningPreparation } from './useOpeningPreparation';
import { PreparationStatus } from './PreparationStatus';
export function OpeningPreparationSummary({
  organizationSlug,
  openingSlug,
}: {
  organizationSlug: string;
  openingSlug: string;
}) {
  const query = useOpeningPreparation(organizationSlug, openingSlug);
  return (
    <div>
      {query.data && <PreparationStatus preparation={query.data} />}
      <ErrorMessage error={query.error} />
    </div>
  );
}
