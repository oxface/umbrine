import { useEffect, useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArchiveIcon, XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogAction,
  AlertDialogCancel,
} from '@umbrine/ui/components/alert-dialog';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { useRoadmapAccess } from '../roadmap/useRoadmapAccess';
import { EvidenceFields } from '../evidence/EvidenceFields';
import { ExperienceSkills } from './ExperienceSkills';
import { ExperienceHistory } from './ExperienceHistory';
import { experienceApi, experienceKey, type Experience } from './api';

export function ExperienceDetailView({
  organizationSlug,
  experienceId,
  personSlug,
}: {
  organizationSlug: string;
  experienceId: string;
  personSlug?: string;
}) {
  const { t } = useTranslation('experience');
  const access = useRoadmapAccess(organizationSlug);
  const allowed = personSlug
    ? (access.query.data?.includes('growth.roadmap.view-assigned') ?? false)
    : access.allowed;
  const query = useQuery({
    queryKey: [
      ...experienceKey(access.userId, organizationSlug),
      personSlug ?? 'own',
      experienceId,
    ],
    queryFn: () => experienceApi.get(organizationSlug, experienceId, personSlug),
    enabled: allowed,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <Link
        to="/organizations/$organizationSlug/experience"
        params={{ organizationSlug }}
        search={{ person: personSlug }}
      >
        {t(($) => $.back)}
      </Link>
      <ErrorMessage error={access.query.error} />
      {!access.query.isPending && !access.query.error && !allowed && <p>{t(($) => $.noAccess)}</p>}
      {allowed && (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(record) => (
            <ExperienceEditor
              key={`${access.userId}:${organizationSlug}:${personSlug ?? 'own'}:${experienceId}`}
              initial={record}
              userId={access.userId}
              organizationSlug={organizationSlug}
              personSlug={personSlug}
            />
          )}
        </QueryContent>
      )}
    </div>
  );
}
function ExperienceEditor({
  initial,
  userId,
  organizationSlug,
  personSlug,
}: {
  initial: Experience;
  userId: string;
  organizationSlug: string;
  personSlug?: string;
}) {
  const { t } = useTranslation('experience');
  const client = useQueryClient();
  const [confirmArchive, setConfirmArchive] = useState(false);
  const editor = useRecordEditor({
    initial,
    editable: !personSlug && !initial.isArchived,
    queryKey: [...experienceKey(userId, organizationSlug), personSlug ?? 'own', initial.id],
    historyKey: [
      ...experienceKey(userId, organizationSlug),
      personSlug ?? 'own',
      initial.id,
      'history',
    ],
    valuesOf: (record) => record.content,
    saveRecord: (value, record) => experienceApi.save(organizationSlug, record, value),
    loadRecord: () => experienceApi.get(organizationSlug, initial.id, personSlug),
    onSaved: async () => {
      await Promise.all([
        client.invalidateQueries({
          queryKey: [...experienceKey(userId, organizationSlug), 'own', 'workspace'],
        }),
        client.invalidateQueries({
          queryKey: [...experienceKey(userId, organizationSlug), 'own', 'list'],
        }),
      ]);
    },
  });
  const archive = useMutation({
    mutationFn: () => experienceApi.archive(organizationSlug, editor.record),
    onSuccess: async (record) => {
      await editor.replaceFromSavedRecord(record);
      setConfirmArchive(false);
    },
    meta: { errorDisplay: 'inline' },
  });
  const error = editor.save.error ?? editor.reload.error ?? archive.error;
  useEffect(() => {
    if (error && 'status' in error && [401, 403, 404].includes(Number(error.status))) {
      client.removeQueries({
        queryKey: [
          ...experienceKey(userId, organizationSlug),
          personSlug ?? 'own',
          initial.id,
          'history',
        ],
      });
      void client.resetQueries({
        queryKey: [...experienceKey(userId, organizationSlug), personSlug ?? 'own', initial.id],
        exact: true,
      });
    }
  }, [client, error, initial.id, organizationSlug, personSlug, userId]);
  const editable = !personSlug && !editor.record.isArchived && !archive.isPending;
  const set = editor.form.setFieldValue;
  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="flex items-start gap-2">
          <h1>{editor.values.title}</h1>
          <ContextHelp article="growth/experience" section="record" label={t(($) => $.title)} />
        </div>
        {editable && (
          <Button
            variant="outline"
            disabled={editor.dirty || editor.pending || !!error}
            onClick={() => setConfirmArchive(true)}
          >
            <ArchiveIcon aria-hidden="true" />
            {t(($) => $.archive)}
          </Button>
        )}
      </div>
      {editable && (
        <EditorStatus
          dirty={editor.dirty}
          pending={editor.pending}
          saveError={editor.save.error}
          error={error}
          retry={editor.retry}
          reload={() => editor.reload.mutate()}
        />
      )}
      {!editor.values.context.trim() ||
      !editor.values.frequency.trim() ||
      !editor.values.responsibilities.trim() ||
      !editor.values.skills.length ? (
        <p className="text-sm text-muted-foreground">{t(($) => $.incomplete)}</p>
      ) : null}
      <RecordTabs
        label={t(($) => $.title)}
        keepMounted
        items={[
          {
            value: 'details',
            label: t(($) => $.details),
            content: (
              <fieldset disabled={!editable} className="max-w-3xl space-y-5">
                <TextField
                  label={t(($) => $.name)}
                  value={editor.values.title}
                  onChange={(value) => set('title', value)}
                />
                <TextField
                  label={t(($) => $.context)}
                  rows={4}
                  value={editor.values.context}
                  onChange={(value) => set('context', value)}
                />
                <div className="grid gap-4 sm:grid-cols-2">
                  <TextField
                    type="date"
                    label={t(($) => $.startsOn)}
                    value={editor.values.startsOn}
                    onChange={(value) => set('startsOn', value)}
                  />
                  <TextField
                    type="date"
                    label={t(($) => $.endsOn)}
                    value={editor.values.endsOn}
                    onChange={(value) => set('endsOn', value)}
                  />
                </div>
                <TextField
                  rows={3}
                  label={t(($) => $.frequency)}
                  value={editor.values.frequency}
                  onChange={(value) => set('frequency', value)}
                />
                <TextField
                  rows={5}
                  label={t(($) => $.responsibilities)}
                  value={editor.values.responsibilities}
                  onChange={(value) => set('responsibilities', value)}
                />
              </fieldset>
            ),
          },
          {
            value: 'skills',
            label: t(($) => $.skills),
            content: (
              <ExperienceSkills
                organizationSlug={organizationSlug}
                userId={userId}
                value={editor.values.skills}
                maximum={Number(editor.record.periodMonths)}
                editable={editable && !editor.dirty && !editor.pending}
                onChange={(value) => set('skills', value)}
              />
            ),
          },
          {
            value: 'evidence',
            label: t(($) => $.evidence),
            content: (
              <EvidenceFields
                value={editor.values.evidence}
                editable={editable}
                onChange={(value) => set('evidence', value)}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <ExperienceHistory
                organizationSlug={organizationSlug}
                userId={userId}
                id={initial.id}
                personSlug={personSlug}
              />
            ),
          },
        ]}
      />
      <AlertDialog
        open={confirmArchive}
        onOpenChange={(open) => {
          if (!archive.isPending) setConfirmArchive(open);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t(($) => $.archiveTitle)}</AlertDialogTitle>
            <AlertDialogDescription>{t(($) => $.archiveHelp)}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={archive.isPending}>
              <XIcon aria-hidden="true" />
              {t(($) => $.cancel)}
            </AlertDialogCancel>
            <AlertDialogAction disabled={archive.isPending} onClick={() => archive.mutate()}>
              <ArchiveIcon aria-hidden="true" />
              {t(($) => $.archive)}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  );
}
