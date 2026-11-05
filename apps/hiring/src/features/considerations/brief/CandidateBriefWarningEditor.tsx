import { candidateBriefSources } from './candidate-brief-sources';
import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { candidateBriefWarningKinds } from './candidate-brief-warnings';
import type { CandidateBriefEditor } from './useCandidateBriefEditor';

export function CandidateBriefWarningEditor({
  editor,
  findingIndex,
}: {
  editor: CandidateBriefEditor;
  findingIndex: number;
}) {
  const { t } = useTranslation('hiring');
  const warnings = editor.content.findings[findingIndex].warnings;
  const path = `content.findings[${findingIndex}].warnings` as const;
  return (
    <section className="grid gap-4" aria-label={t(($) => $['brief.editWarnings'])}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h5 className="m-0 text-sm font-semibold">{t(($) => $['brief.warnings'])}</h5>
        {editor.editable && (
          <Button
            variant="outline"
            size="sm"
            disabled={warnings.length >= 40}
            onClick={() =>
              editor.form.setFieldValue(path, [
                ...warnings,
                { kind: 'MissingEvidence', message: '', sourceKeys: [] },
              ])
            }
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $['brief.addWarning'])}
          </Button>
        )}
      </div>
      {warnings.map((warning, index) => (
        <div
          key={index}
          role="group"
          aria-label={t(($) => $['brief.warningItem'], { number: index + 1 })}
          className="grid gap-3 rounded-lg border border-border p-4"
        >
          <div className="flex items-end gap-3">
            <FieldSelect
              label={t(($) => $['brief.warningKind'])}
              value={warning.kind}
              options={candidateBriefWarningKinds.map((kind) => ({
                value: kind,
                label: t(($) => $[`brief.warningKind.${kind}`]),
              }))}
              disabled={!editor.editable}
              onChange={(value) => {
                const kind = candidateBriefWarningKinds.find((kind) => kind === value);
                if (kind) editor.form.setFieldValue(`${path}[${index}].kind`, kind);
              }}
              className="min-w-0 flex-1"
            />
            {editor.editable && (
              <Button
                variant="ghost"
                size="icon-sm"
                aria-label={t(($) => $['brief.removeWarning'])}
                onClick={() =>
                  editor.form.setFieldValue(
                    path,
                    warnings.filter((_, item) => item !== index),
                  )
                }
              >
                <Trash2Icon aria-hidden="true" />
              </Button>
            )}
          </div>
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $[`brief.warningHelp.${warning.kind}`])}
          </p>
          <TextField
            label={t(($) => $['brief.warningMessage'])}
            value={warning.message}
            rows={3}
            maxLength={8000}
            disabled={!editor.editable}
            onChange={(value) => editor.form.setFieldValue(`${path}[${index}].message`, value)}
          />
          <div className="flex flex-wrap gap-4">
            {candidateBriefSources.map(({ key: source, field, label }) => (
              <label key={source} className="flex min-h-10 items-center gap-2 text-sm">
                <Checkbox
                  checked={warning.sourceKeys.includes(source)}
                  disabled={
                    !editor.editable ||
                    (!warning.sourceKeys.includes(source) && !editor.record.context[field].trim())
                  }
                  onCheckedChange={(checked) =>
                    editor.form.setFieldValue(
                      `${path}[${index}].sourceKeys`,
                      checked
                        ? [...warning.sourceKeys, source]
                        : warning.sourceKeys.filter((key) => key !== source),
                    )
                  }
                />
                {t(($) => $[label])}
              </label>
            ))}
          </div>
        </div>
      ))}
    </section>
  );
}
