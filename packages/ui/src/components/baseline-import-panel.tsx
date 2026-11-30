import { useId, useState, type ReactNode } from 'react';
import { useMutation } from '@tanstack/react-query';
import { DownloadIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Alert, AlertDescription } from './alert';
import { Button, buttonVariants } from './button';
import { ErrorMessage } from './error-message';
import { Input } from './input';
import { RecordPanel } from './record-panel';
import { SaveStatus } from './save-status';
import { useUnsavedChanges } from './unsaved-changes';
import { BaselineImportResults, type ImportRow } from './baseline-import-results';

type ImportPreview = { rows: ImportRow[]; revision?: string | null };
const inline = { errorDisplay: 'inline' } as const;
const maxFileBytes = 512 * 1024;

class UnreadableCsv extends Error {}

export function BaselineImportPanel({
  title,
  description,
  help,
  templateName,
  template,
  previewCsv,
  applyCsv,
  onClose,
}: {
  title: string;
  description: string;
  help?: ReactNode;
  templateName: string;
  template: string;
  previewCsv: (csv: string) => Promise<ImportPreview>;
  applyCsv: (csv: string, revision: string) => Promise<ImportPreview>;
  onClose: () => void;
}) {
  const { t } = useTranslation('common');
  const fileId = useId();
  const fileHint = useId();
  const [file, setFile] = useState<File>();
  const preview = useMutation({
    mutationFn: async (selectedFile: File) => {
      let csv: string;
      try {
        csv = new TextDecoder('utf-8', { fatal: true }).decode(await selectedFile.arrayBuffer());
      } catch {
        throw new UnreadableCsv();
      }
      return { csv, result: await previewCsv(csv) };
    },
    meta: inline,
  });
  const apply = useMutation({
    mutationFn: ({ csv, revision }: { csv: string; revision: string }) => applyCsv(csv, revision),
    meta: inline,
  });
  const busy = preview.isPending || apply.isPending;
  const result = apply.data ?? preview.data?.result;
  const fileTooLarge = !!file && file.size > maxFileBytes;
  const actionable = result?.rows.some((row) => row.action === 'Create' || row.action === 'Update');
  const applyReady = !!(
    result?.revision &&
    actionable &&
    !busy &&
    !apply.isSuccess &&
    !apply.isError
  );
  const fileIssue = fileTooLarge
    ? t(($) => $['csvImport.fileTooLarge'])
    : preview.error instanceof UnreadableCsv
      ? t(($) => $['csvImport.unreadable'])
      : undefined;
  useUnsavedChanges(busy || (!!file && !!actionable && !apply.isSuccess));

  return (
    <RecordPanel title={title} description={description} onClose={onClose} busy={busy}>
      <div className="grid min-w-0 gap-4">
        <div className="flex flex-wrap items-center gap-2">
          <a
            className={buttonVariants({ variant: 'outline' })}
            href={`data:text/csv;charset=utf-8,${encodeURIComponent(template)}`}
            download={templateName}
          >
            <DownloadIcon aria-hidden="true" />
            {t(($) => $['csvImport.download'])}
          </a>
          {help}
        </div>
        <div className="grid min-w-0 gap-2">
          <label htmlFor={fileId} className="text-sm font-medium">
            {t(($) => $['csvImport.file'])}
          </label>
          <Input
            id={fileId}
            type="file"
            accept=".csv,text/csv"
            aria-describedby={fileHint}
            disabled={busy}
            onChange={(event) => {
              setFile(event.currentTarget.files?.[0]);
              preview.reset();
              apply.reset();
            }}
          />
          <p id={fileHint} className="m-0 text-xs text-muted-foreground">
            {t(($) => $['csvImport.fileHint'])}
          </p>
        </div>
        {fileIssue && (
          <Alert variant="destructive">
            <AlertDescription>{fileIssue}</AlertDescription>
          </Alert>
        )}
        <ErrorMessage error={fileIssue ? null : preview.error} />
        <div className="flex flex-wrap items-center gap-3">
          <Button
            variant="outline"
            disabled={!file || fileTooLarge || busy}
            onClick={() => {
              if (!file) return;
              apply.reset();
              preview.mutate(file);
            }}
          >
            {preview.isPending
              ? t(($) => $['csvImport.validating'])
              : t(($) => $['csvImport.preview'])}
          </Button>
          {apply.isSuccess && <SaveStatus state="saved" label={t(($) => $['csvImport.applied'])} />}
        </div>
        {result && <BaselineImportResults rows={result.rows} applied={apply.isSuccess} />}
        <ErrorMessage error={apply.error} />
        {apply.isError && <p className="m-0 text-sm">{t(($) => $['csvImport.previewAgain'])}</p>}
        {result && !apply.isSuccess && (
          <Button
            className="justify-self-start"
            disabled={!applyReady}
            onClick={() => {
              const selected = preview.data;
              if (selected?.result.revision)
                apply.mutate({ csv: selected.csv, revision: selected.result.revision });
            }}
          >
            {apply.isPending ? t(($) => $['csvImport.applying']) : t(($) => $['csvImport.apply'])}
          </Button>
        )}
      </div>
    </RecordPanel>
  );
}
