import { useState } from 'react';
import { LoaderCircleIcon, ChevronDownIcon, PencilIcon, CheckIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormMarkdownField } from '@umbrine/ui/components/form-markdown-field';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
  SheetFooter,
} from '@umbrine/ui/components/sheet';
import { UnsavedChangesDialog } from '@umbrine/ui/components/unsaved-changes-dialog';
import { useTextFormatting, type FormatText } from './useTextFormatting';

export function TextFormattingDialog({
  label,
  sourceText,
  currentText,
  disabled,
  maxLength,
  onFormat,
  onApply,
  onClose,
}: {
  label: string;
  sourceText: string;
  currentText: string;
  disabled?: boolean;
  maxLength?: number;
  onFormat: FormatText;
  onApply: (markdown: string) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('assistant');
  const editor = useTextFormatting(sourceText, onFormat);
  const [confirmClose, setConfirmClose] = useState(false);
  const stale = currentText !== sourceText;
  const tooLong = maxLength !== undefined && editor.values.markdown.length > maxLength;
  const canApply =
    !disabled && !stale && !tooLong && !editor.pending && !!editor.values.markdown.trim();
  const close = () => (editor.hasWork ? setConfirmClose(true) : onClose());
  return (
    <>
      <Sheet
        open
        onOpenChange={(open) => {
          if (!open) close();
        }}
      >
        <SheetContent side="responsive" className="sm:data-[side=responsive]:w-[min(48rem,90vw)]">
          <SheetHeader className="pr-12">
            <SheetTitle>{t(($) => $['formatting.title'], { field: label })}</SheetTitle>
            <SheetDescription>{t(($) => $['formatting.description'])}</SheetDescription>
          </SheetHeader>
          <div className="grid min-h-0 gap-5 overflow-y-auto px-4 pb-4">
            <Collapsible>
              <CollapsibleTrigger render={<Button variant="ghost" size="sm" />}>
                {t(($) => $['formatting.original'])}
                <ChevronDownIcon aria-hidden="true" />
              </CollapsibleTrigger>
              <CollapsibleContent className="mt-3 max-h-72 overflow-auto rounded-md border border-border p-3">
                <p className="m-0 text-sm whitespace-pre-wrap wrap-break-word">{sourceText}</p>
              </CollapsibleContent>
            </Collapsible>
            {editor.values.markdown && (
              <editor.form.Field name="markdown">
                {(field) => (
                  <FormMarkdownField
                    field={field}
                    label={t(($) => $['formatting.proposal'])}
                    rows={12}
                    defaultPreview
                    disabled={editor.pending}
                  />
                )}
              </editor.form.Field>
            )}
            <editor.form.Field name="instruction">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $['formatting.instructions'])}
                  rows={3}
                  disabled={editor.pending || disabled}
                />
              )}
            </editor.form.Field>
            <ErrorMessage error={editor.error} />
            {stale && (
              <p role="status" className="m-0 text-sm text-destructive">
                {t(($) => $['formatting.stale'])}
              </p>
            )}
            {tooLong && (
              <p role="status" className="m-0 text-sm text-destructive">
                {t(($) => $['formatting.tooLong'], { count: maxLength })}
              </p>
            )}
            {editor.pending && (
              <p role="status" className="m-0 flex items-center gap-2 text-sm">
                <LoaderCircleIcon className="size-4 animate-spin" aria-hidden="true" />
                {t(($) => $['formatting.working'])}
              </p>
            )}
          </div>
          <SheetFooter className="border-t border-border">
            <div className="flex flex-wrap gap-2">
              <Button
                disabled={disabled || stale || editor.pending}
                onClick={() => void editor.generate()}
              >
                <PencilIcon aria-hidden="true" />
                {t(($) => $[editor.values.markdown ? 'formatting.refine' : 'formatting.generate'])}
              </Button>
              <Button
                variant="outline"
                disabled={!canApply}
                onClick={() => {
                  if (canApply) onApply(editor.values.markdown);
                }}
              >
                <CheckIcon aria-hidden="true" />
                {t(($) => $['formatting.apply'])}
              </Button>
              <Button variant="outline" onClick={onClose}>
                <XIcon aria-hidden="true" />
                {t(($) => $['formatting.discard'])}
              </Button>
            </div>
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $['formatting.retention'])}
            </p>
          </SheetFooter>
        </SheetContent>
      </Sheet>
      <UnsavedChangesDialog
        open={confirmClose}
        onStay={() => setConfirmClose(false)}
        onLeave={onClose}
      />
    </>
  );
}
