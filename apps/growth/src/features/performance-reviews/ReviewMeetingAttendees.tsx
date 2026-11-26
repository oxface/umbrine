import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { performanceApi, type MeetingRoster, type Review } from './api';

export function ReviewMeetingAttendees({
  organizationSlug,
  review,
  userId,
}: {
  organizationSlug: string;
  review: Review;
  userId: string;
}) {
  const { t } = useTranslation('performanceReviews');
  const client = useQueryClient();
  const queryKey = ['performance-review-meeting', userId, organizationSlug, review.id];
  const query = useQuery({
    queryKey,
    queryFn: () => performanceApi.meetingAttendees(organizationSlug, review.id),
    meta: { errorDisplay: 'inline' },
  });
  const [editing, setEditing] = useState<MeetingRoster>();
  const [saved, setSaved] = useState(false);
  const canEdit = review.canCoordinate;

  return (
    <QueryContent state={query} loading={t(($) => $.loadingMeetingAttendees)}>
      {(roster) => (
        <Card>
          <CardHeader className="flex flex-wrap items-start justify-between gap-3">
            <div className="grid min-w-0 gap-2">
              <h2 className="m-0 text-base font-semibold">{t(($) => $.meetingAttendees)}</h2>
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.meetingAttendanceHelp)}
              </p>
            </div>
            {canEdit && (
              <div className="flex flex-wrap items-center gap-2">
                {saved && <SaveStatus state="saved" label={t(($) => $.meetingAttendeesSaved)} />}
                <Button
                  variant="outline"
                  onClick={() => {
                    setSaved(false);
                    setEditing(roster);
                  }}
                >
                  {t(($) => $.editMeetingAttendees)}
                </Button>
              </div>
            )}
          </CardHeader>
          <CardContent>
            <ul className="m-0 grid gap-2 p-0 text-sm">
              <li className="wrap-break-word">
                {t(($) => $.meetingSubject, { name: review.person.name })}
              </li>
              {roster.attendees.map((person) => (
                <li key={person.userId} className="wrap-break-word">
                  {person.name}
                </li>
              ))}
            </ul>
          </CardContent>
          {canEdit && editing && (
            <MeetingAttendeeEditor
              organizationSlug={organizationSlug}
              reviewId={review.id}
              initial={editing}
              onClose={() => setEditing(undefined)}
              onConflict={() => client.invalidateQueries({ queryKey })}
              onSaved={async (result) => {
                await client.cancelQueries({ queryKey });
                client.setQueryData(queryKey, result);
                setEditing(undefined);
                setSaved(true);
              }}
            />
          )}
        </Card>
      )}
    </QueryContent>
  );
}

function MeetingAttendeeEditor({
  organizationSlug,
  reviewId,
  initial,
  onClose,
  onConflict,
  onSaved,
}: {
  organizationSlug: string;
  reviewId: string;
  initial: MeetingRoster;
  onClose: () => void;
  onConflict: () => Promise<void>;
  onSaved: (result: MeetingRoster) => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const save = useMutation({
    mutationFn: (userIds: string[]) =>
      performanceApi.changeMeetingAttendees(organizationSlug, reviewId, {
        userIds,
        expectedVersion: initial.version,
      }),
    onSuccess: onSaved,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return onConflict();
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { userIds: initial.attendees.map((person) => person.userId) },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value.userIds);
      } catch {
        // Preserve unsaved choices for correction.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);
  const byId = new Map(
    [...initial.attendees, ...initial.candidates].map((person) => [person.userId, person.name]),
  );

  return (
    <RecordPanel title={t(($) => $.editMeetingAttendees)} onClose={onClose} busy={save.isPending}>
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          if (dirty && !save.isPending) void form.handleSubmit();
        }}
      >
        <form.Field name="userIds">
          {(field) => (
            <div className="grid gap-4">
              <FieldSelect
                label={t(($) => $.addMeetingAttendee)}
                value=""
                options={initial.candidates
                  .filter((person) => !field.state.value.includes(person.userId))
                  .map((person) => ({ value: person.userId, label: person.name }))}
                onChange={(id) => field.handleChange([...field.state.value, id])}
                disabled={save.isPending || field.state.value.length >= 100}
              />
              {field.state.value.length > 0 && (
                <ul className="m-0 grid gap-2 p-0 text-sm">
                  {field.state.value.map((id) => (
                    <li
                      key={id}
                      className="flex flex-wrap items-center justify-between gap-2 border-b pb-2"
                    >
                      <span className="min-w-0 wrap-break-word">{byId.get(id)}</span>
                      <Button
                        size="sm"
                        variant="ghost"
                        aria-label={t(($) => $.removeNamedMeetingAttendee, {
                          name: byId.get(id) ?? id,
                        })}
                        disabled={save.isPending}
                        onClick={() =>
                          field.handleChange(field.state.value.filter((item) => item !== id))
                        }
                      >
                        {t(($) => $.removeMeetingAttendee)}
                      </Button>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
        </form.Field>
        <ErrorMessage error={save.error} />
        <Button type="submit" className="w-fit" disabled={!dirty || save.isPending}>
          {t(($) => $.saveMeetingAttendees)}
        </Button>
      </form>
    </RecordPanel>
  );
}
