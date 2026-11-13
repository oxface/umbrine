import { UploadIcon, PencilIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
export function FrameworkActions({
  maintain,
  hasDraft,
  dirty,
  pending,
  error,
  publish,
  revise,
}: {
  maintain: boolean;
  hasDraft: boolean;
  dirty: boolean;
  pending: boolean;
  error: Error | null;
  publish: () => void;
  revise: () => void;
}) {
  const { t } = useTranslation('growth');
  if (!maintain) return null;
  return (
    <Button disabled={dirty || pending || !!error} onClick={hasDraft ? publish : revise}>
      {hasDraft ? <UploadIcon aria-hidden="true" /> : <PencilIcon aria-hidden="true" />}
      {t(($) => (hasDraft ? $.publish : $.revise))}
    </Button>
  );
}
