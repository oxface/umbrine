type RevisionNumber = { number: number | string };
type WorkingRevisions = {
  draft?: RevisionNumber | null;
  published?: RevisionNumber | null;
  publishedRevisions?: readonly RevisionNumber[];
};

// Used only when choosing a new reference. Existing references retain their explicit revision.
export function defaultRevisionNumber(revisions?: WorkingRevisions): string {
  if (revisions?.draft) return String(revisions.draft.number);
  if (revisions?.published) return String(revisions.published.number);
  return (revisions?.publishedRevisions ?? []).reduce(
    (latest, revision) =>
      !latest || BigInt(revision.number) > BigInt(latest) ? String(revision.number) : latest,
    '',
  );
}
