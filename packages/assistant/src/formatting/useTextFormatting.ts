import { useEffect, useRef, useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export type TextFormattingInput = {
  sourceText: string;
  instruction: string;
  previousMarkdown: string | null;
};
export type FormatText = (
  input: TextFormattingInput,
  signal: AbortSignal,
) => Promise<{ markdown: string }>;

export function useTextFormatting(sourceText: string, formatText: FormatText) {
  const form = useForm({ defaultValues: { instruction: '', markdown: '' } });
  const values = useSelector(form.store, (state) => state.values);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<Error | null>(null);
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);
  const hasWork = pending || !!values.markdown || !!values.instruction.trim();
  useUnsavedChanges(hasWork);

  const generate = async () => {
    if (request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setPending(true);
    setError(null);
    const submitted = form.state.values;
    try {
      const proposal = await formatText(
        {
          sourceText,
          instruction: submitted.instruction,
          previousMarkdown: submitted.markdown || null,
        },
        controller.signal,
      );
      if (!controller.signal.aborted) form.setFieldValue('markdown', proposal.markdown);
    } catch (failure) {
      if (!controller.signal.aborted)
        setError(failure instanceof Error ? failure : new Error(String(failure)));
    } finally {
      if (!controller.signal.aborted) setPending(false);
      if (request.current === controller) request.current = null;
    }
  };
  return { form, values, pending, error, hasWork, generate };
}
