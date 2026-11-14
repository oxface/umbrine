import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { BookOpenIcon } from 'lucide-react';

export function HelpNotFound() {
  const { t } = useTranslation('common');
  return (
    <div className="mx-auto max-w-4xl space-y-4">
      <h1>{t(($) => $['help.notFound'])}</h1>
      <Button nativeButton={false} render={<Link to="/" />}>
        <BookOpenIcon aria-hidden="true" />
        {t(($) => $['help.allGuides'])}
      </Button>
    </div>
  );
}
