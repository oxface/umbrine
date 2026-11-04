import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLibraryTable } from '@/shared/library/useLibraryTable';
import { api } from '../api';

export function useInterviewContentCriteria(organizationSlug: string) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['interview-content-list', account.user.id, organizationSlug, 'criteria', list.query],
    queryFn: () => api.listCriteria(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const collection = useLibraryTable({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:interview-content-criteria:columns:v1:${account.user.id}:${organizationSlug}`,
    untitled: t(($) => $['untitled']),
    additionalColumns: [
      {
        id: 'questions',
        header: t(($) => $['content.questions']),
        accessorFn: (row) => row.questionCount ?? 0,
        enableSorting: false,
      },
      {
        id: 'exercises',
        header: t(($) => $['content.exercises']),
        accessorFn: (row) => row.exerciseCount ?? 0,
        enableSorting: false,
      },
    ],
  });
  return { query, collection };
}
