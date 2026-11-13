import { RefreshCwIcon, PencilIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import {
  Card,
  CardHeader,
  CardDescription,
  CardContent,
  CardFooter,
} from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { ApiError } from '../api';
import type { usePersonEditor } from './usePersonEditor';

export function PersonProfilePanel({
  editor,
  canManage,
  error,
}: {
  editor: ReturnType<typeof usePersonEditor>;
  canManage: boolean;
  error: Error | null;
}) {
  const { t } = useTranslation('personnel');
  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
      <Card>
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">
            {canManage ? t(($) => $['personView.profileDraft']) : t(($) => $['personView.profile'])}
          </h2>
          <CardDescription>
            {t(($) => $['personView.draftChangesSaveAutomaticallyApplyTheProfileTo'])}
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-5">
          <div className="space-y-2">
            <label htmlFor="person-name">{t(($) => $['personView.displayName'])}</label>
            <Input
              id="person-name"
              maxLength={200}
              value={editor.draft.displayName}
              disabled={
                !canManage ||
                editor.apply.isPending ||
                editor.accountChange.isPending ||
                editor.hrChange.isPending
              }
              onChange={(event) =>
                editor.update({ ...editor.draft, displayName: event.currentTarget.value })
              }
            />
          </div>
          <div className="space-y-2">
            <label htmlFor="person-email">{t(($) => $['personView.contactEmailOptional'])}</label>
            <Input
              id="person-email"
              maxLength={254}
              value={editor.draft.contactEmail ?? ''}
              disabled={
                !canManage ||
                editor.apply.isPending ||
                editor.accountChange.isPending ||
                editor.hrChange.isPending
              }
              onChange={(event) =>
                editor.update({ ...editor.draft, contactEmail: event.currentTarget.value || null })
              }
              aria-describedby="person-email-help"
            />
            <p id="person-email-help" className="m-0 text-xs text-muted-foreground">
              {t(($) => $['personView.contactEmailDoesNotLinkAnAccountOr'])}
            </p>
          </div>
          <ErrorMessage error={error} />
          {editor.save.error && (
            <div className="space-y-3">
              <Button
                variant="outline"
                onClick={() => editor.save.reset()}
                disabled={editor.save.error instanceof ApiError && editor.save.error.status === 409}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['personView.retrySave'])}
              </Button>
              {editor.save.error instanceof ApiError && editor.save.error.status === 409 && (
                <p className="m-0 text-sm">
                  {t(($) => $['personView.anotherChangeWasSavedReloadThisPageTo'])}
                </p>
              )}
            </div>
          )}
        </CardContent>
        {canManage && (
          <CardFooter className="flex-wrap justify-between gap-3">
            <span className="text-xs text-muted-foreground">
              {t(($) => $['personView.applyingIsASeparateRecordedChange'])}
            </span>
            <Button
              disabled={
                editor.dirty ||
                editor.save.isPending ||
                editor.apply.isPending ||
                editor.accountChange.isPending ||
                editor.hrChange.isPending ||
                !!editor.save.error
              }
              onClick={() => editor.apply.mutate()}
            >
              <PencilIcon aria-hidden="true" />
              {editor.apply.isPending
                ? t(($) => $['personView.applying'])
                : t(($) => $['personView.applyProfile'])}
            </Button>
          </CardFooter>
        )}
      </Card>
      <Card role="region" aria-label={t(($) => $['personView.recordedProfile'])}>
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">
            {t(($) => $['personView.recordedProfile'])}
          </h2>
          <CardDescription>{t(($) => $['personView.theLatestAppliedInformation'])}</CardDescription>
        </CardHeader>
        <CardContent>
          {editor.recorded ? (
            <dl className="m-0 space-y-4">
              <div>
                <dt className="text-xs text-muted-foreground">
                  {t(($) => $['personView.displayName'])}
                </dt>
                <dd className="m-0 wrap-break-word font-medium">{editor.recorded.displayName}</dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">
                  {t(($) => $['personView.contactEmail'])}
                </dt>
                <dd className="m-0 wrap-break-word">
                  {editor.recorded.contactEmail || t(($) => $['personView.notProvided'])}
                </dd>
              </div>
            </dl>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['personView.noProfileHasBeenAppliedYet'])}
            </p>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
