import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type ScheduleEntry = Schema['PerformanceReviewScheduleEntry'];
export type RecurrenceSettings = Schema['PerformanceReviewRecurrenceSettings'];
export type SaveRecurrence = Schema['SavePerformanceReviewRecurrence'];
export type SaveFirstTarget = Schema['SaveFirstPerformanceReviewTarget'];
export type CareerLevelCadence = Schema['CareerLevelReviewCadence'];
export type ReviewMeetingCalendar = Schema['ReviewMeetingCalendar'];
export type ReviewMeetingPreview = Schema['ReviewMeetingPreview'];
export type ReviewMeetingWindow = Schema['ReviewMeetingWindow'];

const root = '/api/organizations/{organizationSlug}/growth/performance-reviews/recurrence' as const;

const scheduleKey = (userId: string, organizationSlug: string) =>
  ['performance-review-schedule', userId, organizationSlug] as const;

/**
 * Schedule cache keys. A fixed kind always follows the organization, and caller-supplied values
 * (person slugs from links, months, pages) only follow their own kind, so a value such as
 * `settings` can never alias or prefix another entry.
 */
export const reviewScheduleKeys = {
  all: scheduleKey,
  settings: (userId: string, organizationSlug: string) =>
    [...scheduleKey(userId, organizationSlug), 'settings'] as const,
  assigned: (userId: string, organizationSlug: string) =>
    [...scheduleKey(userId, organizationSlug), 'assigned'] as const,
  assignedPage: (
    userId: string,
    organizationSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) => [...scheduleKey(userId, organizationSlug), 'assigned', 'page', page] as const,
  person: (userId: string, organizationSlug: string, personSlug: string) =>
    [...scheduleKey(userId, organizationSlug), 'person', personSlug] as const,
  // The planner and the default calendar view read the same current-month entry.
  calendar: (userId: string, organizationSlug: string, month?: string) =>
    [...scheduleKey(userId, organizationSlug), 'calendar', month ?? null] as const,
};

export const reviewScheduleApi = {
  settings: (organizationSlug: string) =>
    client.GET(`${root}/settings`, { params: { path: { organizationSlug } } }),
  saveSettings: (organizationSlug: string, body: SaveRecurrence) =>
    client.PUT(`${root}/settings`, { params: { path: { organizationSlug } }, body }),
  list: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(`${root}/assigned`, { params: { path: { organizationSlug }, query: page } }),
  person: (organizationSlug: string, personSlug: string) =>
    client.GET(`${root}/assigned/{personSlug}`, {
      params: { path: { organizationSlug, personSlug } },
    }),
  saveTarget: (organizationSlug: string, personSlug: string, body: SaveFirstTarget) =>
    client.PUT(`${root}/assigned/{personSlug}/first-target`, {
      params: { path: { organizationSlug, personSlug } },
      body,
    }),
  chooseCadence: (
    organizationSlug: string,
    personSlug: string,
    body: Schema['ChooseReviewCadenceAssignment'],
  ) =>
    client.PUT(`${root}/assigned/{personSlug}/cadence-assignment`, {
      params: { path: { organizationSlug, personSlug } },
      body,
    }),
  calendar: (organizationSlug: string, month?: string) =>
    client.GET(`${root}/meetings`, { params: { path: { organizationSlug }, query: { month } } }),
  previewMeetings: (organizationSlug: string, body: Schema['PreviewReviewMeetings']) =>
    client.POST(`${root}/meetings/preview`, { params: { path: { organizationSlug } }, body }),
  saveMeetings: (organizationSlug: string, body: Schema['SaveReviewMeetings']) =>
    client.PUT(`${root}/meetings`, { params: { path: { organizationSlug } }, body }),
  prepare: (organizationSlug: string, personSlug: string) =>
    client.POST(`${root}/assigned/{personSlug}/prepare`, {
      params: { path: { organizationSlug, personSlug } },
    }),
};
