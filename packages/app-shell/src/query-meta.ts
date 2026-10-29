import '@tanstack/react-query';

interface PortalQueryMeta extends Record<string, unknown> {
  errorDisplay?: 'inline' | 'toast';
}

interface PortalMutationMeta extends PortalQueryMeta {
  activity?: 'save' | 'work';
}

declare module '@tanstack/react-query' {
  interface Register {
    queryMeta: PortalQueryMeta;
    mutationMeta: PortalMutationMeta;
  }
}
