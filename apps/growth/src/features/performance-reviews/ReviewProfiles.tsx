import { useState } from 'react';
import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { ListPlusIcon, ListChecksIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Button } from '@umbrine/ui/components/button';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { performanceApi, type Preparation } from './api';

type Reference = NonNullable<Preparation['currentProfile']>;
export function ReviewProfiles({
  organizationSlug,
  userId,
  content,
  onChange,
}: {
  organizationSlug: string;
  userId: string;
  content: Preparation;
  onChange: (value: Preparation) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const [replacing, setReplacing] = useState(false);
  const reference = content.targetProfile ?? content.currentProfile;
  const definition = useQuery({
    queryKey: [
      'growth-review-profile',
      userId,
      organizationSlug,
      reference?.slug,
      reference?.revision,
    ],
    queryFn: () => {
      if (!reference) throw new Error('Select a role profile before reading its requirements.');
      return performanceApi.profile(organizationSlug, reference.slug, Number(reference.revision));
    },
    enabled: !!reference,
    meta: { errorDisplay: 'inline' },
  });
  const missing =
    definition.data?.content.requirements.filter(
      (requirement) => !content.skills.some((skill) => skill.skillSlug === requirement.skillSlug),
    ) ?? [];
  return (
    <section className="space-y-4">
      <div className="grid gap-4 sm:grid-cols-2">
        {(['currentProfile', 'targetProfile'] as const).map((field) => (
          <ProfilePicker
            key={field}
            organizationSlug={organizationSlug}
            userId={userId}
            label={t(($) => (field === 'currentProfile' ? $.currentProfile : $.targetProfile))}
            value={content[field]}
            onChange={(value) => onChange({ ...content, [field]: value })}
          />
        ))}
      </div>
      <ErrorMessage error={definition.error} />
      {reference && (
        <div className="flex flex-wrap items-center gap-3">
          <Button
            variant="outline"
            disabled={!missing.length || definition.isFetching}
            onClick={() =>
              onChange({
                ...content,
                skills: [
                  ...content.skills,
                  ...missing.map((requirement) => ({
                    skillSlug: requirement.skillSlug,
                    revision: requirement.revision,
                    targetLevelKey: requirement.levelKey,
                    pointKeys: [],
                  })),
                ],
              })
            }
          >
            <ListPlusIcon aria-hidden="true" />
            {t(($) => $.addProfileSkills, { count: missing.length })}
          </Button>
          <Button
            variant="outline"
            disabled={!definition.data || definition.isFetching}
            onClick={() => setReplacing(true)}
          >
            <ListChecksIcon aria-hidden="true" />
            {t(($) => $.useFullProfile)}
          </Button>
          <span className="text-sm text-muted-foreground">{reference.name}</span>
        </div>
      )}
      <AlertDialog open={replacing} onOpenChange={setReplacing}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.useFullProfile)}</AlertDialogTitle>
            <AlertDialogDescription>
              {t(($) => $.replaceScopeHelp, { name: reference?.name ?? '' })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>
              <XIcon aria-hidden="true" />
              {t(($) => $.dismiss)}
            </AlertDialogCancel>
            <AlertDialogAction
              disabled={!definition.data || definition.isFetching}
              onClick={() => {
                if (definition.data)
                  onChange({
                    ...content,
                    skills: definition.data.content.requirements.map((requirement) => ({
                      skillSlug: requirement.skillSlug,
                      revision: requirement.revision,
                      targetLevelKey: requirement.levelKey,
                      pointKeys: [],
                    })),
                    isPartial: false,
                  });
                setReplacing(false);
              }}
            >
              <ListChecksIcon aria-hidden="true" />
              {t(($) => $.useFullProfile)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  );
}
function ProfilePicker({
  organizationSlug,
  userId,
  label,
  value,
  onChange,
}: {
  organizationSlug: string;
  userId: string;
  label: string;
  value: Reference | null | undefined;
  onChange: (value: Reference | null) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const [input, setInput] = useState('');
  const search = useDebouncedValue(input, 200);
  const query = useInfiniteQuery({
    queryKey: ['growth-review-profile-options', userId, organizationSlug, search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => performanceApi.profiles(organizationSlug, search, pageParam),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const choices = Array.from(
    new Map(
      [...(value ? [value] : []), ...(query.data?.pages.flatMap((page) => page.items) ?? [])].map(
        (profile) => [`${profile.slug}:${profile.revision}`, profile],
      ),
    ).values(),
  );
  return (
    <FieldSelect
      label={label}
      value={value ? `${value.slug}:${value.revision}` : ''}
      options={[
        { value: '', label: t(($) => $.chooseProfile) },
        ...choices.map((profile) => ({
          value: `${profile.slug}:${profile.revision}`,
          label: profile.name,
        })),
      ]}
      onChange={(key) =>
        onChange(choices.find((profile) => `${profile.slug}:${profile.revision}` === key) ?? null)
      }
      onSearch={setInput}
      loading={query.isFetching || input !== search}
      error={query.error}
      onRetry={() => void query.refetch()}
      hasMore={query.hasNextPage}
      onLoadMore={() => void query.fetchNextPage()}
    />
  );
}
