import { useTranslation } from '@umbrine/i18n';

type Snapshot = {
  Name: string;
  Participants: { PersonId: string; DisplayName: string }[];
  SelectedMaterials: { Slug: string; Revision: number; Name: string }[];
  Sections: {
    Section: { Key: string; Title: string; Minutes: number | null };
    Selection: { ParticipantIds: string[]; Materials: { Slug: string; Revision: number }[] };
  }[];
};

// The owning audit adapter admits the event schema before interpreting its application payload.
export function PreparationHistorySnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const preparation = payload as Snapshot;
  return (
    <div className="grid gap-4">
      <p className="m-0 font-medium">{preparation.Name}</p>
      {preparation.Sections.map((item) => (
        <div key={item.Section.Key} className="grid gap-2">
          <p className="m-0 text-sm font-medium">
            {item.Section.Title}
            {item.Section.Minutes != null &&
              ` · ${t(($) => $['interviewPreparation.budget'], { minutes: item.Section.Minutes })}`}
          </p>
          <p className="m-0 text-xs">
            {item.Selection.ParticipantIds.map(
              (id) =>
                preparation.Participants.find((person) => person.PersonId === id)?.DisplayName ??
                t(($) => $['interviewPreparation.unavailable']),
            ).join(', ')}
          </p>
          {item.Selection.Materials.length > 0 && (
            <ul className="m-0 list-disc space-y-1 pl-5">
              {item.Selection.Materials.map((material) => (
                <li key={material.Slug}>
                  {preparation.SelectedMaterials.find(
                    (source) =>
                      source.Slug === material.Slug && source.Revision === material.Revision,
                  )?.Name ?? material.Slug}
                </li>
              ))}
            </ul>
          )}
        </div>
      ))}
    </div>
  );
}
