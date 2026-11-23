import { ChevronDownIcon } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from '@umbrine/ui/components/collapsible';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { HandbookNavigation } from './HandbookNavigation';

export function HandbookLayout({
  organizationSlug,
  children,
}: {
  organizationSlug: string;
  children: ReactNode;
}) {
  const { t } = useTranslation('handbook');
  const [navigationOpen, setNavigationOpen] = useState(false);

  return (
    <PageLayout className="lg:grid-cols-[14rem_minmax(0,1fr)] xl:grid-cols-[16rem_minmax(0,1fr)]">
      <Card className="hidden min-w-0 self-start lg:sticky lg:top-6 lg:block lg:max-h-[calc(100dvh-3rem)] lg:overflow-y-auto">
        <CardContent className="grid gap-3 px-3">
          <p className="m-0 px-3 text-sm font-semibold">{t(($) => $.heading)}</p>
          <HandbookNavigation organizationSlug={organizationSlug} />
        </CardContent>
      </Card>
      <Collapsible
        className="min-w-0 lg:hidden"
        open={navigationOpen}
        onOpenChange={setNavigationOpen}
      >
        <CollapsibleTrigger
          render={<Button variant="outline" className="group w-full justify-between" />}
        >
          {t(($) => $.pageNavigation)}
          <ChevronDownIcon aria-hidden="true" className="group-aria-expanded:rotate-180" />
        </CollapsibleTrigger>
        <CollapsibleContent>
          <Card className="mt-2">
            <CardContent className="px-3">
              <HandbookNavigation
                organizationSlug={organizationSlug}
                onSelect={() => setNavigationOpen(false)}
              />
            </CardContent>
          </Card>
        </CollapsibleContent>
      </Collapsible>
      <div className="@container min-w-0">{children}</div>
    </PageLayout>
  );
}
