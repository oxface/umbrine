import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';

export function PortalRouteError() {
  const { t } = useTranslation('common');
  return (
    <main className="mx-auto max-w-xl p-6">
      <Card role="alert">
        <CardHeader>
          <h1 className="m-0 text-xl">{t(($) => $['feedback.unexpectedTitle'])}</h1>
        </CardHeader>
        <CardContent className="flex flex-col items-start gap-4">
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['feedback.unexpectedDescription'])}
          </p>
          <Button onClick={() => window.location.reload()}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['feedback.reload'])}
          </Button>
        </CardContent>
      </Card>
    </main>
  );
}
