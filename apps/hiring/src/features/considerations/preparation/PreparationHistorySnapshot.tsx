import { PreparationMaterialGroup } from './PreparationMaterialGroup';
import { Markdown } from '@umbrine/ui/components/markdown';
import { useTranslation } from '@umbrine/i18n';

type Snapshot = {
  Name: string;
  Participants: { PersonId: string; DisplayName: string }[];
  SelectedMaterials: { Slug: string; Revision: number; Name: string }[];
  Sections: {
    Section: { Key: string; Title: string; Minutes: number | null };
    Selection: {
      DeliveryNotes?: string;
      ParticipantIds: string[];
      Materials: {
        Slug: string;
        Revision: number;
        IsBackup?: boolean;
        Rationale?: string;
        DiscussionGuide?: string;
        PlannedMinutes?: number | null;
      }[];
    };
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
          {item.Selection.DeliveryNotes && <Markdown>{item.Selection.DeliveryNotes}</Markdown>}
          {item.Selection.Materials.length > 0 &&
            [false, true].map((isBackup) => {
              const selected = item.Selection.Materials.filter(
                (material) => Boolean(material.IsBackup) === isBackup,
              );
              return (
                <PreparationMaterialGroup
                  key={String(isBackup)}
                  isBackup={isBackup}
                  count={selected.length}
                >
                  <ul className="m-0 list-disc space-y-1 pl-5">
                    {selected.map((material) => (
                      <li key={material.Slug}>
                        {preparation.SelectedMaterials.find(
                          (source) =>
                            source.Slug === material.Slug && source.Revision === material.Revision,
                        )?.Name ?? material.Slug}
                        {material.Rationale && <Markdown>{material.Rationale}</Markdown>}
                        {material.PlannedMinutes != null && (
                          <p className="m-0 text-xs">
                            {t(($) => $['interviewPreparation.budget'], {
                              minutes: material.PlannedMinutes,
                            })}
                          </p>
                        )}
                        {material.DiscussionGuide && (
                          <Markdown>{material.DiscussionGuide}</Markdown>
                        )}
                      </li>
                    ))}
                  </ul>
                </PreparationMaterialGroup>
              );
            })}
        </div>
      ))}
    </div>
  );
}
