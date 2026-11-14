import { createContext, useContext, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { HelpLink } from '@umbrine/ui/components/help-link';
import { helpDestination, type HelpEnvironment } from './help-destination';

const HelpEnvironmentContext = createContext<HelpEnvironment>({});

export function HelpProvider({
  environment,
  children,
}: {
  environment: HelpEnvironment;
  children: ReactNode;
}) {
  return <HelpEnvironmentContext value={environment}>{children}</HelpEnvironmentContext>;
}

export function ContextHelp({
  article,
  section,
  label,
}: {
  article?: string;
  section?: string;
  label?: string;
}) {
  const { t } = useTranslation('common');
  const environment = useContext(HelpEnvironmentContext);
  const href = helpDestination(environment, article, section);
  if (!href) return null;
  return (
    <HelpLink
      label={
        label ? t(($) => $['help.aboutNewTab'], { topic: label }) : t(($) => $['help.openNewTab'])
      }
      render={<a href={href} target="_blank" rel="noopener noreferrer" />}
    />
  );
}
