import { ChevronDownIcon, FileUpIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from '@umbrine/ui/components/dropdown-menu';
import type { RelationshipDataset } from './RelationshipImportPanel';

export type PeopleImportDataset = 'people' | RelationshipDataset;

export function PeopleImportMenu({
  onSelect,
  canManage,
  canManageAffiliations,
  canManageReportingLines,
}: {
  onSelect: (dataset: PeopleImportDataset) => void;
  canManage: boolean;
  canManageAffiliations: boolean;
  canManageReportingLines: boolean;
}) {
  const { t } = useTranslation('personnel');
  return (
    <DropdownMenu>
      <DropdownMenuTrigger render={<Button variant="outline" />}>
        <FileUpIcon aria-hidden="true" />
        {t(($) => $['peopleView.importMenu'])}
        <ChevronDownIcon aria-hidden="true" />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        {canManage && (
          <>
            <DropdownMenuItem onClick={() => onSelect('people')}>
              {t(($) => $['peopleView.importCsv'])}
            </DropdownMenuItem>
            <DropdownMenuItem onClick={() => onSelect('employment')}>
              {t(($) => $['peopleView.importEmployment'])}
            </DropdownMenuItem>
          </>
        )}
        {canManageAffiliations && (
          <DropdownMenuItem onClick={() => onSelect('affiliations')}>
            {t(($) => $['peopleView.importAffiliations'])}
          </DropdownMenuItem>
        )}
        {canManageReportingLines && (
          <DropdownMenuItem onClick={() => onSelect('managers')}>
            {t(($) => $['peopleView.importManagers'])}
          </DropdownMenuItem>
        )}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
