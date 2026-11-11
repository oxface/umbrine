import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
export function FrameworkActions({
  maintain,
  hasDraft,
  dirty,
  pending,
  saveError,
  error,
  publish,
  revise,
  retry,
  reload,
}: {
  maintain: boolean;
  hasDraft: boolean;
  dirty: boolean;
  pending: boolean;
  saveError: Error | null;
  error: Error | null;
  publish: () => void;
  revise: () => void;
  retry: () => void;
  reload: () => void;
}) {
  const { t } = useTranslation('growth');
  return (
    <div className="space-y-3">
      <ErrorMessage error={error} />
      {maintain && (
        <div className="flex flex-wrap items-center gap-3">
          {hasDraft ? (
            <>
              <SaveStatus
                state={saveError ? 'error' : pending ? 'saving' : dirty ? 'unsaved' : 'saved'}
              />
              <Button disabled={dirty || pending || !!saveError} onClick={publish}>
                {t(($) => $.publish)}
              </Button>
            </>
          ) : (
            <Button disabled={pending} onClick={revise}>
              {t(($) => $.revise)}
            </Button>
          )}
          {saveError && (
            <Button variant="outline" onClick={retry} disabled={pending}>
              {t(($) => $.retry)}
            </Button>
          )}
          {(dirty || error) && (
            <Button
              variant="outline"
              onClick={reload}
              disabled={pending}
              title={t(($) => $.reloadHelp)}
            >
              {t(($) => $.reload)}
            </Button>
          )}
        </div>
      )}
      {!hasDraft && <p className="text-sm">{t(($) => $.publishedHelp)}</p>}
    </div>
  );
}
