import { useState } from 'react';
import { useNavigate } from '@tanstack/react-router';
import { useQuery, useMutation } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLibraryTable } from '../../../shared/library/useLibraryTable';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { api as criteriaApi } from '@/features/criteria/api';
import { defaultRevisionNumber } from '@/shared/revisions/defaultRevision';
import { api, type Kind } from '../api';

export function useInterviewContentList(organizationSlug: string, criterionSlug?: string) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const navigate = useNavigate();
  const permissions = useHiringPermissions(organizationSlug);
  const list = useServerCollection();
  const [kind, setKind] = useState<Kind | ''>('');
  const query = useQuery({
    queryKey: [
      'interview-content-list',
      account.user.id,
      organizationSlug,
      list.query,
      kind,
      criterionSlug,
    ],
    queryFn: () =>
      api.list(organizationSlug, { ...list.query, kind: kind || undefined, criterionSlug }),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: async (kind: Kind) => {
      const criterion = criterionSlug
        ? await criteriaApi.get(organizationSlug, criterionSlug)
        : undefined;
      return api.create(
        organizationSlug,
        kind,
        criterionSlug && criterion
          ? { criterionSlug, revision: Number(defaultRevisionNumber(criterion)) }
          : undefined,
      );
    },
    onSuccess: (result) => {
      return navigate({
        to: '/organizations/$organizationSlug/interview-content/$itemSlug',
        params: { organizationSlug, itemSlug: result.slug },
        search: { fromCriterion: criterionSlug },
      });
    },
  });
  const collection = useLibraryTable({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:interview-content:columns:v1:${account.user.id}:${organizationSlug}`,
    untitled: t(($) => $['content.untitled']),
  });
  return {
    query,
    kind,
    setKind: (value: Kind | '') => {
      setKind(value);
      list.setPageIndex(0);
    },
    create,
    collection,
    canCreate: permissions.canMaintainContent,
    permissionError: permissions.error,
  };
}
