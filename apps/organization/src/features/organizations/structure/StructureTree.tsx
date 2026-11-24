import type { CSSProperties } from 'react';
import { ChevronRightIcon, CornerDownRightIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from '@umbrine/ui/components/collapsible';
import {
  currentUnitLead,
  kindLabels,
  type StructureDefinition,
  type StructureWorkspace,
} from './api';

export function StructureTree({
  workspace,
  onOpen,
}: {
  workspace: StructureWorkspace;
  onOpen: (unit: StructureDefinition) => void;
}) {
  const { t } = useTranslation('organization');
  const units = workspace.definitions.filter((row) => row.kind !== 'Location' && !row.archivedAt);
  const byParent = new Map<string | null, StructureDefinition[]>();
  for (const unit of units) {
    const parent = unit.parentId ?? null;
    const siblings = byParent.get(parent) ?? [];
    siblings.push(unit);
    byParent.set(parent, siblings);
  }

  const leads = new Map(
    workspace.unitLeads
      .filter((lead) => currentUnitLead(lead, workspace.today))
      .map((lead) => [lead.unitId, lead]),
  );
  if (units.length === 0)
    return <p className="m-0 text-sm text-muted-foreground">{t(($) => $['structure.empty'])}</p>;

  function branch(unit: StructureDefinition, depth: number) {
    const children = byParent.get(unit.id) ?? [];
    const lead = leads.get(unit.id);
    return (
      <Collapsible key={unit.id} render={<li />} defaultOpen>
        <div
          className="grid min-w-0 gap-x-5 gap-y-1 rounded-md p-2 hover:bg-muted/50 sm:grid-cols-[minmax(0,1fr)_minmax(0,1fr)] sm:items-center"
          style={{ '--unit-indent': `${Math.min(depth, 4) * 1.25}rem` } as CSSProperties}
        >
          <div className="flex min-w-0 items-start gap-2 ps-(--unit-indent)">
            {children.length > 0 ? (
              <CollapsibleTrigger
                aria-label={t(($) => $['structure.toggleBranch'], { name: unit.name })}
                render={<Button size="icon" variant="ghost" />}
                className="group shrink-0"
              >
                <ChevronRightIcon aria-hidden="true" className="group-aria-expanded:rotate-90" />
              </CollapsibleTrigger>
            ) : (
              <span className="grid size-8 shrink-0 place-items-center text-muted-foreground">
                {depth > 0 && <CornerDownRightIcon aria-hidden="true" className="size-4" />}
              </span>
            )}
            <div className="flex min-h-8 min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
              <Button
                variant="link"
                onClick={() => onOpen(unit)}
                className="h-auto max-w-full min-w-0 justify-start px-0 py-1.5 text-start wrap-anywhere whitespace-normal"
              >
                {unit.name}
              </Button>
              <Badge variant="outline">{t(($) => $[kindLabels[unit.kind]])}</Badge>
            </div>
          </div>
          <span className="ms-[calc(var(--unit-indent)+2.5rem)] min-w-0 text-sm wrap-anywhere text-muted-foreground sm:ms-0">
            {lead?.title
              ? t(($) => $['structure.leadNameAndTitle'], {
                  name: lead.personName,
                  title: lead.title,
                })
              : (lead?.personName ?? t(($) => $['structure.vacant']))}
          </span>
        </div>
        {children.length > 0 && (
          <CollapsibleContent render={<ul />} className="m-0 list-none p-0">
            {children.map((child) => branch(child, depth + 1))}
          </CollapsibleContent>
        )}
      </Collapsible>
    );
  }

  return (
    <ul aria-label={t(($) => $['structure.hierarchy'])} className="m-0 list-none p-0">
      {byParent.get(null)?.map((unit) => branch(unit, 0))}
    </ul>
  );
}
