import { SaveIcon, RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { OpeningTeamPersonPicker } from './OpeningTeamPersonPicker';
import { preparationApi, type Preparation } from './api';
export function OpeningTeamForm({
  organizationSlug,
  openingSlug,
  initial,
}: {
  organizationSlug: string;
  openingSlug: string;
  initial: Preparation;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const guard = useUnsavedChangesController();
  const [saved, setSaved] = useState(initial);
  const form = useForm({
    defaultValues: { coordinator: initial.coordinator, reviewer: initial.reviewer },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty =
    values.coordinator?.personId !== saved.coordinator?.personId ||
    values.reviewer?.personId !== saved.reviewer?.personId;
  const teamUnchanged =
    saved.coordinator?.personId === initial.coordinator?.personId &&
    saved.reviewer?.personId === initial.reviewer?.personId;
  const refresh = useRefreshPhase();
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      preparationApi.saveTeam(organizationSlug, openingSlug, {
        expectedVersion: teamUnchanged ? initial.version : saved.version,
        coordinatorPersonId: values.coordinator?.personId ?? null,
        reviewerPersonId: values.reviewer?.personId ?? null,
      }),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      setSaved(result);
      form.reset({ coordinator: result.coordinator, reviewer: result.reviewer });
      client.setQueryData(
        ['opening-preparation', account.user.id, organizationSlug, openingSlug],
        result,
      );
      refresh.enter(run);

      await client.invalidateQueries({
        queryKey: ['opening-history', account.user.id, organizationSlug, openingSlug],
      });
    },
  });
  useUnsavedChanges(dirty || (save.isPending && !refresh.isActive(save)));
  return (
    <div className="grid gap-4">
      <OpeningTeamPersonPicker
        label={t(($) => $['preparation.coordinator'])}
        organizationSlug={organizationSlug}
        value={values.coordinator}
        onChange={(person) => form.setFieldValue('coordinator', person)}
        disabled={save.isPending}
      />
      <OpeningTeamPersonPicker
        label={t(($) => $['preparation.reviewer'])}
        organizationSlug={organizationSlug}
        value={values.reviewer}
        onChange={(person) => form.setFieldValue('reviewer', person)}
        disabled={save.isPending}
      />
      <ErrorMessage error={save.error} />
      <Button
        className="justify-self-start"
        disabled={!dirty || save.isPending}
        onClick={() => save.mutate()}
      >
        <SaveIcon aria-hidden="true" />
        {t(($) => $['preparation.saveTeam'])}
      </Button>
      {!teamUnchanged && !save.isPending && (
        <div className="grid gap-2">
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['preparation.teamChanged'])}
          </p>
          <Button
            variant="outline"
            className="justify-self-start"
            onClick={async () => {
              if (await guard.confirm()) {
                setSaved(initial);
                form.reset({ coordinator: initial.coordinator, reviewer: initial.reviewer });
                save.reset();
              }
            }}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['types.reload'])}
          </Button>
        </div>
      )}
    </div>
  );
}
