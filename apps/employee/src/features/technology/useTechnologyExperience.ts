import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { technologyApi, type SaveTechnologyExperience, type TechnologyExperience } from './api';

export function useTechnologyExperience(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = ['my-technology-experience', user.id, organizationSlug] as const;
  const meta = { errorDisplay: 'inline' } as const;
  const entries = useQuery({
    queryKey,
    queryFn: () => technologyApi.list(organizationSlug),
    retry: false,
    meta,
  });
  const refresh = () => client.invalidateQueries({ queryKey });
  const save = useMutation({
    mutationFn: ({ id, body }: { id?: string; body: SaveTechnologyExperience }) =>
      id
        ? technologyApi.update(organizationSlug, id, body)
        : technologyApi.create(organizationSlug, body),
    onSuccess: refresh,
    onError: refresh,
    meta,
  });
  const remove = useMutation({
    mutationFn: (entry: TechnologyExperience) => technologyApi.remove(organizationSlug, entry),
    onSuccess: refresh,
    onError: refresh,
    meta,
  });
  return { entries, save, remove };
}
