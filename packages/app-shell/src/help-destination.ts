export type HelpEnvironment = { readonly VITE_HELP_ORIGIN?: string };

export function helpDestination(environment: HelpEnvironment, article?: string, section?: string) {
  const origin = environment.VITE_HELP_ORIGIN?.replace(/\/+$/, '');
  if (!origin) return undefined;
  const path = article ? `/${article.split('/').map(encodeURIComponent).join('/')}` : '/';
  return `${origin}${path}${section ? `#help-${encodeURIComponent(section)}` : ''}`;
}
