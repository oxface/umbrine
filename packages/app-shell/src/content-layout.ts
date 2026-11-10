import { useMatches } from '@tanstack/react-router';

export type ContentLayout = 'standard' | 'workspace';

declare module '@tanstack/react-router' {
  interface StaticDataRouteOption {
    contentLayout?: ContentLayout;
  }
}

/** Descendants may override an ancestor's layout; ordinary routes use the standard shell. */
export function usePortalContentLayout(): ContentLayout {
  return useMatches({
    select: (matches) =>
      matches.reduce<ContentLayout>(
        (layout, match) => match.staticData.contentLayout ?? layout,
        'standard',
      ),
  });
}
