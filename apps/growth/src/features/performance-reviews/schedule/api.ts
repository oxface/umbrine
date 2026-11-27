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
