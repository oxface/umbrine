import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { preparationApi } from './api';
export function useOpeningPreparation(organizationSlug: string, openingSlug: string) {
  const account = useAccount();
  return useQuery({
    queryKey: ['opening-preparation', account.user.id, organizationSlug, openingSlug],
    queryFn: () => preparationApi.get(organizationSlug, openingSlug),
    refetchInterval: 10_000,
    meta: { errorDisplay: 'inline' },
  });
}
