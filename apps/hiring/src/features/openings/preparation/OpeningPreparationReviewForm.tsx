import { RefreshCwIcon, CheckIcon } from 'lucide-react';
import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { preparationApi, type Preparation } from './api';
export function OpeningPreparationReviewForm({
  organizationSlug,
  openingSlug,
  preparation,
  authoringPending,
}: {
  organizationSlug: string;
  openingSlug: string;
  preparation: Preparation;
  authoringPending: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const [basis, setBasis] = useState(preparation);
  const changed =
    basis.currentFingerprint !== preparation.currentFingerprint ||
    String(basis.version) !== String(preparation.version) ||
    String(basis.openingVersion) !== String(preparation.openingVersion) ||
    basis.sourceVersion !== preparation.sourceVersion;
  const form = useForm({ defaultValues: { comment: '' } });
  const comment = useSelector(form.store, (state) => state.values.comment);
  const refresh = useRefreshPhase();
  const review = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      preparationApi.recordReview(organizationSlug, openingSlug, {
        expectedVersion: basis.version,
        expectedOpeningVersion: basis.openingVersion,
        expectedSourceVersion: basis.sourceVersion,
        expectedFingerprint: basis.currentFingerprint,
        comment,
      }),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      client.setQueryData(
        ['opening-preparation', account.user.id, organizationSlug, openingSlug],
        result,
      );
      form.reset();
      setBasis(result);
      refresh.enter(run);

      await client.invalidateQueries({
        queryKey: ['opening-history', account.user.id, organizationSlug, openingSlug],
      });
    },
  });
  useUnsavedChanges(!!comment.trim() || (review.isPending && !refresh.isActive(review)));
  if (!preparation.canReview && !comment.trim())
    return (
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['preparation.reviewAuthority'])}
      </p>
    );
  return (
    <div className="grid gap-4">
      <form.Field name="comment">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['preparation.comment'])}
            rows={3}
            maxLength={8000}
            disabled={review.isPending}
          />
        )}
      </form.Field>
      {!preparation.canReview && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['preparation.reviewAuthority'])}
        </p>
      )}
      <ErrorMessage error={review.error} />
      {changed && (
        <div className="grid gap-2">
          <p className="m-0 text-sm">{t(($) => $['preparation.basisChanged'])}</p>
          <Button
            variant="outline"
            className="justify-self-start"
            disabled={review.isPending || authoringPending}
            onClick={() => {
              setBasis(preparation);
              review.reset();
            }}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['preparation.refreshBasis'])}
          </Button>
        </div>
      )}
      {authoringPending && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['preparation.waitForSave'])}
        </p>
      )}
      <Button
        className="justify-self-start"
        disabled={review.isPending || changed || authoringPending || !preparation.canReview}
        onClick={() => review.mutate()}
      >
        <CheckIcon aria-hidden="true" />
        {t(($) => $['preparation.recordReview'])}
      </Button>
    </div>
  );
}
