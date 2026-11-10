import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewSession = components['schemas']['InterviewSessionDetail'];
export type InterviewSummary = components['schemas']['InterviewSessionSummary'];
export type InterviewNotes = components['schemas']['InterviewNotes'];
export type InterviewEvidence = components['schemas']['InterviewEvidence'];
export const interviewsApi = {
  list: (
    organizationSlug: string,
    page: { pageIndex: number; pageSize: number; search?: string },
    considerationSlug?: string,
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interviews', {
        params: {
          path: { organizationSlug },
          query: {
            PageIndex: page.pageIndex,
            PageSize: page.pageSize,
            search: page.search,
            considerationSlug,
          },
        },
      }),
    ),
  start: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['StartInterviewSession'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interviews',
        { params: { path: { organizationSlug, considerationSlug } }, body },
      ),
    ),
  get: (organizationSlug: string, interviewSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}', {
        params: { path: { organizationSlug, interviewSlug } },
      }),
    ),
  share: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['ShareInterviewSession'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/sharing',
        { params: { path: { organizationSlug, interviewSlug } }, body },
      ),
    ),
  changeClock: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['ChangeInterviewClock'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/clock', {
        params: { path: { organizationSlug, interviewSlug } },
        body,
      }),
    ),
  updateReference: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['UpdateInterviewReference'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/reference',
        { params: { path: { organizationSlug, interviewSlug } }, body },
      ),
    ),
  notes: (organizationSlug: string, interviewSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/notes', {
        params: { path: { organizationSlug, interviewSlug } },
      }),
    ),
  saveNotes: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['SaveInterviewNotes'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/notes', {
        params: { path: { organizationSlug, interviewSlug } },
        body,
      }),
    ),
  history: (
    organizationSlug: string,
    interviewSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/history',
        {
          params: {
            path: { organizationSlug, interviewSlug },
            query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
          },
        },
      ),
    ),
  notesHistory: (
    organizationSlug: string,
    interviewSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/notes/history',
        {
          params: {
            path: { organizationSlug, interviewSlug },
            query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
          },
        },
      ),
    ),
};
