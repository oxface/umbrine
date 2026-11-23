import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { PencilIcon, SaveIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
  SheetFooter,
} from '@umbrine/ui/components/sheet';
import { interviewsApi, type InterviewSession } from './api';
import { InterviewContextFromBrief } from './InterviewContextFromBrief';

export function InterviewReferenceEditor({
  organizationSlug,
  session,
}: {
  organizationSlug: string;
  session: InterviewSession;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const [open, setOpen] = useState(false);
  const [baseVersion, setBaseVersion] = useState(session.version);
  const [savedText, setSavedText] = useState(session.sharedContext);
  const form = useForm({ defaultValues: { sharedContext: session.sharedContext } });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = values.sharedContext !== savedText;
  useUnsavedChanges(open && dirty);
  const unsaved = useUnsavedChangesController();
  const save = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: () =>
      interviewsApi.updateReference(organizationSlug, session.slug, {
        ...form.state.values,
        expectedVersion: baseVersion,
      }),
    onSuccess: async (result) => {
      await client.cancelQueries({
        queryKey: ['interview', account.user.id, organizationSlug, session.slug],
      });
      client.setQueryData(['interview', account.user.id, organizationSlug, session.slug], result);
      await client.invalidateQueries({
        queryKey: ['interview-session-history', account.user.id, organizationSlug, session.slug],
      });
      setSavedText(result.sharedContext);
      form.reset({ sharedContext: result.sharedContext });
      setOpen(false);
    },
  });
  return (
    <>
      <Button
        variant="outline"
        size="sm"
        onClick={() => {
          form.reset({ sharedContext: session.sharedContext });
          setSavedText(session.sharedContext);
          setBaseVersion(session.version);
          save.reset();
          setOpen(true);
        }}
      >
        <PencilIcon aria-hidden="true" />
        {t(($) => $['interviews.editReference'])}
      </Button>
      <Sheet
        open={open}
        onOpenChange={async (next) => {
          if (save.isPending) return;
          if (!next && dirty && !(await unsaved.confirm())) return;
          setOpen(next);
        }}
      >
        <SheetContent
          side="responsive"
          className="h-[90dvh] sm:data-[side=responsive]:w-[min(40rem,90vw)]"
        >
          <SheetHeader>
            <SheetTitle>{t(($) => $['interviews.editReference'])}</SheetTitle>
            <SheetDescription>{t(($) => $['interviews.referenceEditingHelp'])}</SheetDescription>
          </SheetHeader>
          <div className="grid min-h-0 flex-1 content-start gap-5 overflow-y-auto p-4 pt-0">
            {session.considerationSlug && (
              <InterviewContextFromBrief
                organizationSlug={organizationSlug}
                considerationSlug={session.considerationSlug}
                disabled={save.isPending}
                onUse={(text) => form.setFieldValue('sharedContext', text)}
              />
            )}
            <form.Field name="sharedContext">
              {(field) => (
                <FormTextField
                  field={field}
                  rows={12}
                  maxLength={128000}
                  disabled={save.isPending}
                  label={t(($) => $['interviews.sharedContext'])}
                  description={t(($) => $['interviews.experienceReferenceHelp'])}
                />
              )}
            </form.Field>
            <ErrorMessage error={save.error} />
          </div>
          <SheetFooter>
            <Button disabled={save.isPending || !dirty} onClick={() => save.mutate()}>
              <SaveIcon aria-hidden="true" />
              {t(($) => $['interviews.saveReference'])}
            </Button>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </>
  );
}
