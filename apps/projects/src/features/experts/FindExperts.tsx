import { SearchIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from '@umbrine/ui/components/collapsible';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Input } from '@umbrine/ui/components/input';
import { candidateOptions } from '../projects/candidate-options';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import type { ExpertCandidate } from './api';
import { ExpertCriteriaFields, expertCriteria, type CriteriaDraft } from './ExpertCriteriaFields';
import { ExpertMatchEvidence } from './ExpertMatchEvidence';
import {
  useExpertCandidates,
  useExpertTechnologySuggestions,
  type CandidateSearch,
} from './useExpertRequests';

type CandidateRow = ExpertCandidate & { id: string };

export function FindExperts({
  organizationSlug,
  criteria,
  onCriteriaChange,
  selected,
  onChange,
  disabled,
}: {
  organizationSlug: string;
  criteria: CriteriaDraft;
  onCriteriaChange: (criteria: CriteriaDraft) => void;
  selected: ExpertCandidate[];
  onChange: (people: ExpertCandidate[]) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('projects');
  const [input, setInput] = useState('');
  const [search, setSearch] = useState<CandidateSearch | null>(null);
  const candidates = useExpertCandidates(organizationSlug, search);
  const suggestions =
    useExpertTechnologySuggestions(
      organizationSlug,
      search && 'criteria' in search ? search.criteria.technologies : [],
    ).data ?? [];
  const selectedIds = new Set(selected.map((person) => person.personId));
  const peopleById = new Map(
    [...selected, ...(candidates.data ?? [])].map((person) => [
      person.personId,
      { id: person.personId, displayName: person.displayName, slug: person.personSlug },
    ]),
  );
  const labels = new Map(
    candidateOptions([...peopleById.values()], ({ displayName, slug }) =>
      t(($) => $.personWithAddress, { person: displayName, address: slug }),
    ).map(({ value, label }) => [value, label]),
  );
  const name = (person: ExpertCandidate) => labels.get(person.personId) ?? person.displayName;
  const request = expertCriteria(criteria);
  const canSearch = !disabled && input.trim().length >= 2;

  const columns: ProjectColumn<CandidateRow>[] = [
    { id: 'name', header: t(($) => $.person), accessorFn: name, enableSorting: false },
    {
      id: 'expertise',
      header: t(($) => $.expertMatchEvidence),
      enableSorting: false,
      cell: ({ row: { original } }) => <ExpertMatchEvidence candidate={original} />,
    },
    {
      id: 'select',
      header: t(($) => $.selectExpert),
      enableSorting: false,
      cell: ({ row: { original } }) => (
        <Checkbox
          aria-label={t(($) => $.selectNamedExpert, { name: name(original) })}
          checked={selectedIds.has(original.personId)}
          disabled={disabled}
          onCheckedChange={(checked) =>
            onChange(
              checked
                ? [...selected, original]
                : selected.filter((person) => person.personId !== original.personId),
            )
          }
        />
      ),
    },
  ];

  return (
    <section className="grid min-w-0 content-start gap-4" aria-label={t(($) => $.findExperts)}>
      <h2 className="m-0 text-lg font-semibold">{t(($) => $.findExperts)}</h2>
      <section
        className="grid gap-3 rounded-xl border border-border bg-card p-4"
        aria-label={t(($) => $.expertCriteria)}
      >
        <h3 className="m-0 text-base font-semibold">{t(($) => $.expertCriteria)}</h3>
        <ExpertCriteriaFields
          criteria={criteria}
          onChange={(value) => {
            onCriteriaChange(value);
            if (search && 'criteria' in search) setSearch(null);
          }}
          disabled={disabled}
        />
        <Button
          type="button"
          className="w-fit"
          variant="outline"
          disabled={disabled || request.technologies.length === 0}
          onClick={() => setSearch({ criteria: request })}
        >
          <SearchIcon aria-hidden="true" />
          {t(($) => $.searchExpertProfiles)}
        </Button>
        {suggestions.length > 0 && (
          <div
            className="grid gap-2"
            role="group"
            aria-label={t(($) => $.expertTechnologySuggestions)}
          >
            <h4 className="m-0 text-sm font-medium">{t(($) => $.expertTechnologySuggestions)}</h4>
            <ul className="m-0 flex list-none flex-wrap gap-2 p-0">
              {suggestions.map(({ enteredTerm, suggestedTerm }) => (
                <li key={JSON.stringify([enteredTerm, suggestedTerm])}>
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    disabled={disabled}
                    onClick={() => {
                      const corrected = {
                        ...criteria,
                        technologies: request.technologies
                          .map((term) => (term === enteredTerm ? suggestedTerm : term))
                          .join(', '),
                      };
                      onCriteriaChange(corrected);
                      setSearch({ criteria: expertCriteria(corrected) });
                    }}
                  >
                    {t(($) => $.expertUseSuggestedTechnology, { enteredTerm, suggestedTerm })}
                  </Button>
                </li>
              ))}
            </ul>
          </div>
        )}
      </section>
      <Collapsible>
        <CollapsibleTrigger render={<Button variant="ghost" size="sm" />}>
          {t(($) => $.lookupExpert)}
        </CollapsibleTrigger>
        <CollapsibleContent className="flex flex-wrap items-end gap-2 pt-3">
          <label className="grid min-w-44 flex-1 gap-2 text-sm font-medium">
            {t(($) => $.expertSearch)}
            <Input
              value={input}
              disabled={disabled}
              maxLength={200}
              onChange={(event) => setInput(event.currentTarget.value)}
              onKeyDown={(event) => {
                if (event.key !== 'Enter') return;
                event.preventDefault();
                if (canSearch) setSearch({ nameOrSkill: input.trim() });
              }}
            />
          </label>
          <Button
            type="button"
            variant="outline"
            disabled={!canSearch}
            onClick={() => setSearch({ nameOrSkill: input.trim() })}
          >
            <SearchIcon aria-hidden="true" />
            {t(($) => $.searchExperts)}
          </Button>
        </CollapsibleContent>
      </Collapsible>
      {search && (
        <QueryContent state={candidates} loading={t(($) => $.loadingExperts)}>
          {(people) => (
            <ProjectCollection
              columns={columns}
              initialSorting={[]}
              rows={people.map((person) => ({ ...person, id: person.personId }))}
              label={t(($) => $.expertSearchResults)}
              searchLabel={t(($) => $.filterExpertsByName)}
              empty={t(($) => $.noExpertMatches)}
              recordLabel={name}
            />
          )}
        </QueryContent>
      )}
    </section>
  );
}
