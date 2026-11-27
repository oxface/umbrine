import { problemMessage, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from './badge';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from './table';

export type ImportRow = {
  record: string | number;
  sourceKey?: string | null;
  name?: string | null;
  detail?: string | null;
  action: 'Create' | 'Update' | 'Unchanged' | 'Invalid';
  error?: string | null;
};

const actions: ImportRow['action'][] = ['Create', 'Update', 'Unchanged', 'Invalid'];

export function BaselineImportResults({ rows, applied }: { rows: ImportRow[]; applied: boolean }) {
  const { t } = useTranslation('common');
  const locale = useLocale();
  const counts = new Map(
    actions.map((action) => [action, rows.filter((row) => row.action === action).length]),
  );
  const resultLabel = t(($) => $[applied ? 'csvImport.importedRows' : 'csvImport.previewRows']);
  const badge = (row: ImportRow) => {
    const label =
      applied && row.action === 'Create'
        ? 'created'
        : applied && row.action === 'Update'
          ? 'updated'
          : row.action;
    return (
      <Badge variant={row.action === 'Invalid' ? 'destructive' : 'secondary'}>
        {t(($) => $[`csvImport.action.${label}`])}
      </Badge>
    );
  };
  const details = (row: ImportRow) => (row.error ? problemMessage(row.error, locale) : row.detail);

  return (
    <section aria-label={resultLabel} className="grid min-w-0 gap-3">
      <div aria-live="polite" className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm">
        {actions.map((action) => {
          const count = counts.get(action) ?? 0;
          return count ? (
            <span key={action}>{t(($) => $[`csvImport.count.${action}`], { count })}</span>
          ) : null;
        })}
      </div>
      <div className="hidden max-h-80 overflow-auto rounded-lg border border-border sm:block">
        <Table aria-label={resultLabel}>
          <TableHeader>
            <TableRow>
              <TableHead>{t(($) => $['csvImport.record'])}</TableHead>
              <TableHead>{t(($) => $['csvImport.sourceKey'])}</TableHead>
              <TableHead>{t(($) => $['csvImport.name'])}</TableHead>
              <TableHead>{t(($) => $['csvImport.result'])}</TableHead>
              <TableHead>{t(($) => $['csvImport.details'])}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.map((row) => (
              <TableRow key={row.record}>
                <TableCell className="tabular-nums">{row.record}</TableCell>
                <TableCell className="max-w-28 whitespace-normal wrap-break-word">
                  {row.sourceKey}
                </TableCell>
                <TableCell className="max-w-36 whitespace-normal wrap-break-word">
                  {row.name}
                </TableCell>
                <TableCell>{badge(row)}</TableCell>
                <TableCell className="max-w-48 whitespace-normal wrap-break-word">
                  {details(row)}
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      <ul className="m-0 grid max-h-80 list-none gap-2 overflow-auto p-0 sm:hidden">
        {rows.map((row) => (
          <li key={row.record} className="grid gap-1 rounded-lg border border-border p-3 text-sm">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-medium">
                {t(($) => $['csvImport.recordNumber'], { record: row.record })}
              </span>
              {badge(row)}
            </div>
            {row.name && <span className="wrap-break-word">{row.name}</span>}
            {row.sourceKey && (
              <span className="text-xs wrap-break-word text-muted-foreground">
                {t(($) => $['csvImport.sourceKeyValue'], { key: row.sourceKey })}
              </span>
            )}
            {details(row) && (
              <span className="wrap-break-word text-muted-foreground">{details(row)}</span>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
