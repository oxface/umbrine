import type { HandbookDraftSummary } from './api';

export function publicationState(page: Pick<HandbookDraftSummary, 'version' | 'publishedVersion'>) {
  if (page.publishedVersion == null) return 'draft';
  return String(page.publishedVersion) === String(page.version)
    ? 'published'
    : 'unpublishedChanges';
}
