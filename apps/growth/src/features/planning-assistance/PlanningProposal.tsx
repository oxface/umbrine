import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ProfileRequirements } from '../framework/ProfileRequirements';
import { SkillRubric } from '../framework/SkillRubric';
import { SkillReference } from '../roadmap/SkillMapping';
import type { PlanningProposal as Proposal } from './api';

export function PlanningProposal({
  proposal,
  organizationSlug,
  selected,
  onSelect,
}: {
  proposal: Proposal;
  organizationSlug: string;
  selected?: number[];
  onSelect?: (selected: number[]) => void;
}) {
  const { t } = useTranslation('growth');
  const toggle = (index: number, checked: boolean) =>
    onSelect?.(
      checked ? [...(selected ?? []), index] : (selected ?? []).filter((x) => x !== index),
    );
  return (
    <div className="grid min-w-0 gap-5">
      {proposal.baselines.map((item, index) => (
        <section
          key={item.content.skillSlug}
          className="space-y-3 rounded-lg border border-border p-4"
        >
          {onSelect && (
            <label className="flex items-center gap-2 text-sm">
              <Checkbox
                checked={selected?.includes(index) ?? false}
                onCheckedChange={(checked) => toggle(index, checked === true)}
              />
              {t(($) => $.planning.selectBaseline)}
            </label>
          )}
          <SkillReference
            organizationSlug={organizationSlug}
            requirement={{ ...item.content, pointKey: null }}
          />
          <p className="text-sm">
            {item.content.assessedOn} · {item.content.source}
          </p>
          <p className="whitespace-pre-wrap text-sm">{item.content.notes}</p>
        </section>
      ))}
      {proposal.objectives.map((objective, index) => (
        <section key={index} className="space-y-3 rounded-lg border border-border p-4">
          {onSelect && (
            <label className="flex items-center gap-2 text-sm">
              <Checkbox
                checked={selected?.includes(index) ?? false}
                onCheckedChange={(checked) => toggle(index, checked === true)}
              />
              {t(($) => $.planning.selectObjective)}
            </label>
          )}
          <h3>{objective.title}</h3>
          <p className="whitespace-pre-wrap text-sm">{objective.activities}</p>
          <p className="whitespace-pre-wrap text-sm">{objective.evidenceExpectations}</p>
          {objective.dueOn && <p className="text-sm">{objective.dueOn}</p>}
          {objective.requirements.map((requirement) => (
            <SkillReference
              key={`${requirement.skillSlug}:${requirement.revision}:${requirement.levelKey}:${requirement.pointKey ?? ''}`}
              organizationSlug={organizationSlug}
              requirement={requirement}
            />
          ))}
        </section>
      ))}
      {proposal.skill && (
        <section className="min-w-0 space-y-4">
          <h3>{proposal.skill.name}</h3>
          <p className="whitespace-pre-wrap">{proposal.skill.description}</p>
          <SkillRubric levels={proposal.skill.levels} editable={false} update={() => {}} />
        </section>
      )}
      {proposal.profile && (
        <section className="min-w-0 space-y-4">
          <h3>{proposal.profile.name}</h3>
          <p className="whitespace-pre-wrap text-sm">{proposal.profile.description}</p>
          <ProfileRequirements
            organizationSlug={organizationSlug}
            requirements={proposal.profile.requirements}
            labels={proposal.profileRequirements ?? []}
            editable={false}
            onChange={() => {}}
          />
        </section>
      )}
      {proposal.tags && (
        <section className="grid gap-3">
          <h3 className="m-0 text-sm font-semibold">{t(($) => $.planning.suggestedTags)}</h3>
          {!proposal.tags.length && (
            <p className="text-sm text-muted-foreground">{t(($) => $.planning.noSuggestedTags)}</p>
          )}
          {proposal.tags.map((tag, index) => (
            <div key={tag.id} className="grid gap-2 rounded-lg border border-border p-3">
              <label className="flex items-center gap-2 text-sm font-medium">
                {onSelect && (
                  <Checkbox
                    checked={selected?.includes(index) ?? false}
                    onCheckedChange={(checked) => toggle(index, checked === true)}
                  />
                )}
                {tag.group ? `${tag.name} · ${tag.group}` : tag.name}
              </label>
              <p className="m-0 wrap-break-word text-sm text-muted-foreground">{tag.reason}</p>
            </div>
          ))}
        </section>
      )}
      {!!proposal.questions.length && (
        <div>
          <h3>{t(($) => $.planning.questions)}</h3>
          <ul className="list-disc space-y-2 pl-5">
            {proposal.questions.map((question, index) => (
              <li key={index} className="text-sm">
                {question}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
