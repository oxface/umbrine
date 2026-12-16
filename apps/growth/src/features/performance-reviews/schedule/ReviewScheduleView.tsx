import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { CalendarDaysIcon, ListIcon, Settings2Icon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import {
  reviewScheduleApi,
  reviewScheduleKeys,
  type ReviewMeetingCalendar,
  type ScheduleEntry,
} from './api';
import { RecurrenceSettingsPanel } from './RecurrenceSettingsPanel';
import { ScheduledReviewPanel } from './ScheduledReviewPanel';
import { ReviewMeetingPlanner } from './ReviewMeetingPlanner';
import { ReviewMeetingCalendarView } from './ReviewMeetingCalendarView';

export function ReviewScheduleView({
  organizationSlug,
  canPrepare,
  canConfigure,
  personSlug,
  onPerson,
}: {
  organizationSlug: string;
  canPrepare: boolean;
  canConfigure: boolean;
  personSlug?: string;
  onPerson: (personSlug?: string) => void;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const cache = useQueryClient();
  const [editingSettings, setEditingSettings] = useState(false);
  const [saved, setSaved] = useState<'recurrenceSettingsSaved' | 'meetingDatesSaved'>();
  const [view, setView] = useState<'schedule' | 'calendar'>('schedule');
  const [month, setMonth] = useState<string>();
  const [planningPeople, setPlanningPeople] = useState<string[]>();
  const onPlanned = async (calendar: ReviewMeetingCalendar) => {
    await cache.invalidateQueries({ queryKey: reviewScheduleKeys.all(user.id, organizationSlug) });
    cache.setQueryData(
      reviewScheduleKeys.calendar(user.id, organizationSlug, calendar.month),
      calendar,
    );
    setPlanningPeople(undefined);
    setMonth(calendar.month);
    setView('calendar');
    setSaved('meetingDatesSaved');
  };
  const settingsKey = reviewScheduleKeys.settings(user.id, organizationSlug);
  const assignedKey = reviewScheduleKeys.assigned(user.id, organizationSlug);
  const query = useQuery({
    queryKey: settingsKey,
    queryFn: () => reviewScheduleApi.settings(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <div className="grid gap-4">
      <QueryContent state={query} loading={t(($) => $.scheduleLoading)}>
        {(settings) => {
          const schedulingEnabled =
            settings.enabled || settings.careerLevels.some((rule) => rule.enabled);
          return (
            <>
              <CollectionToolbar>
                <p className="m-0 grow text-sm text-muted-foreground">
                  {settings.enabled
                    ? t(($) => $.reviewTimingSummary, {
                        interval: settings.intervalMonths,
                        lead: settings.preparationLeadMonths,
                      })
                    : t(($) =>
                        schedulingEnabled ? $.careerLevelCadenceActive : $.recurrenceDisabled,
                      )}
                </p>
                {canPrepare && (
                  <Button
                    variant="outline"
                    onClick={() => setView(view === 'schedule' ? 'calendar' : 'schedule')}
                  >
                    {view === 'schedule' ? (
                      <CalendarDaysIcon aria-hidden="true" />
                    ) : (
                      <ListIcon aria-hidden="true" />
                    )}
                    {t(($) => $[view === 'schedule' ? 'reviewMeetingCalendar' : 'reviewSchedule'])}
                  </Button>
                )}
                {canConfigure && (
                  <Button
                    variant="outline"
                    onClick={() => {
                      setSaved(undefined);
                      setEditingSettings(true);
                    }}
                  >
                    <Settings2Icon aria-hidden="true" />
                    {t(($) => $.recurrenceSettings)}
                  </Button>
                )}
              </CollectionToolbar>
              {saved && (
                <div>
                  <SaveStatus state="saved" label={t(($) => $[saved])} />
                </div>
              )}
              {canPrepare && view === 'schedule' && (
                <AssignedReviewSchedule
                  organizationSlug={organizationSlug}
                  schedulingEnabled={schedulingEnabled}
                  selected={personSlug}
                  onSelect={onPerson}
                  onPlan={setPlanningPeople}
                />
              )}
              {canPrepare && view === 'calendar' && (
                <ReviewMeetingCalendarView
                  organizationSlug={organizationSlug}
                  month={month}
                  onMonth={setMonth}
                />
              )}
              {canPrepare && planningPeople && (
                <ReviewMeetingPlanner
                  organizationSlug={organizationSlug}
                  personSlugs={planningPeople}
                  onClose={() => setPlanningPeople(undefined)}
                  onPlanned={onPlanned}
                />
              )}
              {canPrepare && personSlug && (
                <ScheduledReviewPanel
                  key={personSlug}
                  organizationSlug={organizationSlug}
                  personSlug={personSlug}
                  schedulingEnabled={schedulingEnabled}
                  onClose={() => onPerson()}
                  onChanged={async (entry) => {
                    if (entry)
                      cache.setQueryData(
                        reviewScheduleKeys.person(user.id, organizationSlug, personSlug),
                        entry,
                      );
                    await cache.invalidateQueries({ queryKey: assignedKey });
                  }}
                />
              )}
              {editingSettings && (
                <RecurrenceSettingsPanel
                  organizationSlug={organizationSlug}
                  settings={settings}
                  onClose={() => setEditingSettings(false)}
                  onSaved={async (result) => {
                    cache.setQueryData(settingsKey, result);
                    await cache.invalidateQueries({ queryKey: assignedKey });
                    setEditingSettings(false);
                    setSaved('recurrenceSettingsSaved');
                  }}
                />
              )}
            </>
          );
        }}
      </QueryContent>
    </div>
  );
}

function AssignedReviewSchedule({
  organizationSlug,
  schedulingEnabled,
  selected,
  onSelect,
  onPlan,
}: {
  organizationSlug: string;
  schedulingEnabled: boolean;
  selected?: string;
  onSelect: (personSlug: string) => void;
  onPlan: (personSlugs: string[]) => void;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const [selectedPeople, setSelectedPeople] = useState(() => new Set<string>());
  const togglePerson = (slug: string, checked: boolean) => {
    setSelectedPeople((previous) => {
      const changed = new Set(previous);
      if (checked) changed.add(slug);
      else changed.delete(slug);
      return changed;
    });
  };
  const query = useQuery({
    queryKey: reviewScheduleKeys.assignedPage(user.id, organizationSlug, page),
    queryFn: () => reviewScheduleApi.list(organizationSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDate = (date: string | null) => (date ? dates.format(new Date(date)) : '—');
  const columns: ColumnDef<typeof collectionTableFeatures, ScheduleEntry>[] = [
    {
      id: 'select',
      header: t(($) => $.selectReview),
      cell: ({ row }) => {
        const { person } = row.original;
        const checked = selectedPeople.has(person.personSlug);
        return (
          <Checkbox
            aria-label={t(($) => $.selectReviewFor, { name: person.name })}
            checked={checked}
            disabled={!checked && selectedPeople.size >= 100}
            onCheckedChange={(value) => togglePerson(person.personSlug, value === true)}
          />
        );
      },
    },
    { id: 'employee', accessorFn: (row) => row.person.name, header: t(($) => $.person) },
    {
      id: 'careerLevel',
      header: t(($) => $.careerLevel),
      accessorFn: (row) =>
        row.needsCadenceAssignment ? t(($) => $.cadenceChoiceNeeded) : row.careerLevel || '—',
    },
    {
      id: 'status',
      header: t(($) => $.requestStatus),
      cell: ({ row }) => (
        <Badge variant={row.original.status === 'Overdue' ? 'destructive' : 'secondary'}>
          {t(
            ($) =>
              $[
                !row.original.cadenceEnabled && row.original.status === 'Unscheduled'
                  ? 'trackingOnly'
                  : row.original.status
              ],
          )}
        </Badge>
      ),
    },
    {
      id: 'prepareOn',
      accessorFn: (row) => formatDate(row.prepareOn),
      header: t(($) => $.prepareOn),
    },
    {
      id: 'targetOn',
      accessorFn: (row) => formatDate(row.targetOn),
      header: t(($) => $.reviewTargetOn),
    },
    {
      id: 'plannedMeeting',
      accessorFn: (row) => formatDate(row.plannedMeetingOn),
      header: t(($) => $.plannedMeeting),
    },
    {
      id: 'lastClosedOn',
      accessorFn: (row) =>
        row.lastClosedOn ? formatDate(row.lastClosedOn) : t(($) => $.noApprovedReview),
      header: t(($) => $.lastClosedOn),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    getRowId: (entry) => entry.person.personSlug,
    manualPagination: true,
    state: {
      pagination: page,
      columnVisibility: {
        careerLevel: schedulingEnabled,
        status: schedulingEnabled,
        prepareOn: schedulingEnabled,
        targetOn: schedulingEnabled,
      },
    },
    enableSorting: false,
    rowCount: Number(query.data?.totalCount ?? 0),
  });

  return (
    <div className="grid gap-3">
      <CollectionToolbar>
        <Button disabled={selectedPeople.size === 0} onClick={() => onPlan([...selectedPeople])}>
          {t(($) => $.planSelectedReviews, { selection: selectedPeople.size })}
        </Button>
        {selectedPeople.size > 0 && (
          <Button variant="ghost" onClick={() => setSelectedPeople(new Set())}>
            {t(($) => $.clearPlannedSelection)}
          </Button>
        )}
      </CollectionToolbar>
      <QueryContent state={query} loading={t(($) => $.scheduleLoading)}>
        {(data) =>
          data.items.length ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $.reviewSchedule)}
                identityColumn="employee"
                recordLabel={(entry) => entry.person.name}
                onOpenRecord={(entry) => onSelect(entry.person.personSlug)}
                selectedRecordId={selected}
                columnWidths={
                  schedulingEnabled
                    ? {
                        select: '7%',
                        employee: '17%',
                        careerLevel: '13%',
                        status: '12%',
                        prepareOn: '10%',
                        targetOn: '11%',
                        plannedMeeting: '12%',
                        lastClosedOn: '18%',
                      }
                    : { select: '9%', employee: '32%', plannedMeeting: '24%', lastClosedOn: '35%' }
                }
              />
              {Number(data.totalCount) > page.pageSize && (
                <CollectionPagination
                  total={Number(data.totalCount)}
                  {...page}
                  onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                  onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
                />
              )}
            </div>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $.emptyReviewSchedule)}</p>
          )
        }
      </QueryContent>
    </div>
  );
}
