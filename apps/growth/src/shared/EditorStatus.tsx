import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
export function EditorStatus({
  dirty,
  pending,
  saveError,
  error,
  retry,
  reload,
  showStatus = true,
}: {
  dirty: boolean;
  pending: boolean;
  saveError: Error | null;
  error: Error | null;
  retry: () => void;
  reload: () => void;
  showStatus?: boolean;
}) {
  const { t } = useTranslation('growth');
  return (
    <div className="space-y-3">
      <ErrorMessage error={error} />
      <div className="flex flex-wrap items-center gap-3">
        {showStatus && (
          <SaveStatus
            state={saveError ? 'error' : pending ? 'saving' : dirty ? 'unsaved' : 'saved'}
          />
        )}
        {saveError && (
          <Button variant="outline" disabled={pending} onClick={retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.retry)}
          </Button>
        )}
        {(dirty || error) && (
          <Button
            variant="outline"
            disabled={pending}
            onClick={reload}
            title={t(($) => $.reloadHelp)}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.reload)}
          </Button>
        )}
      </div>
    </div>
  );
}
