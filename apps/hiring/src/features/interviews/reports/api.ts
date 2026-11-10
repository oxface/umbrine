import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewReport = components['schemas']['InterviewReportDetail'];
export type InterviewReportContent = components['schemas']['InterviewReportContent'];
export type InterviewReportConversation = components['schemas']['InterviewReportConversation'];
export type InterviewPublishedReport = components['schemas']['InterviewPublishedReportDetail'];
export type InterviewPublishedReportSummary =
  components['schemas']['InterviewPublishedReportSummary'];
export type InterviewReportCompletion = components['schemas']['InterviewReportCompletionDetail'];
export type InterviewReportCompletionSummary =
  components['schemas']['InterviewReportCompletionSummary'];
const path = (organizationSlug: string, interviewSlug: string) => ({
  path: { organizationSlug, interviewSlug },
});
const conversationPath = (
  organizationSlug: string,
  interviewSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, interviewSlug, conversationId } });
export const reportApi = {
  publishedReports: (
    organizationSlug: string,
    interviewSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/published',
        {
          params: {
            ...path(organizationSlug, interviewSlug),
            query: { PageIndex: query.pageIndex, PageSize: query.pageSize },
          },
        },
      ),
    ),
  publishedReport: (organizationSlug: string, interviewSlug: string, completionId: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/published/{completionId}',
        {
          params: { path: { organizationSlug, interviewSlug, completionId } },
        },
      ),
    ),
  complete: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['CompleteInterviewReport'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/complete',
        { params: path(organizationSlug, interviewSlug), body },
      ),
    ),
  startRevision: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['StartInterviewReportRevision'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/revise',
        { params: path(organizationSlug, interviewSlug), body },
      ),
    ),
  completions: (
    organizationSlug: string,
    interviewSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/completions',
        {
          params: {
            ...path(organizationSlug, interviewSlug),
            query: { PageIndex: query.pageIndex, PageSize: query.pageSize },
          },
        },
      ),
    ),
  completion: (organizationSlug: string, interviewSlug: string, completionId: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/completions/{completionId}',
        { params: { path: { organizationSlug, interviewSlug, completionId } } },
      ),
    ),
  get: (organizationSlug: string, interviewSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report', {
        params: path(organizationSlug, interviewSlug),
      }),
    ),
  save: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['SaveInterviewReport'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report', {
        params: path(organizationSlug, interviewSlug),
        body,
      }),
    ),
  history: (
    organizationSlug: string,
    interviewSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/history',
        {
          params: {
            ...path(organizationSlug, interviewSlug),
            query: { PageIndex: query.pageIndex, PageSize: query.pageSize },
          },
        },
      ),
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interviews/report-assistance', {
        params: { path: { organizationSlug } },
      }),
    ),
  getLatestConversation: (organizationSlug: string, interviewSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/conversation',
        { params: path(organizationSlug, interviewSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    interviewSlug: string,
    body: components['schemas']['GenerateInterviewReportProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/conversations',
        { params: path(organizationSlug, interviewSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    interviewSlug: string,
    conversationId: string,
    body: components['schemas']['RefineInterviewReportProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/conversations/{conversationId}/refine',
        { params: conversationPath(organizationSlug, interviewSlug, conversationId), body },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    interviewSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyInterviewReportProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/conversations/{conversationId}/apply',
        { params: conversationPath(organizationSlug, interviewSlug, conversationId), body },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    interviewSlug: string,
    conversationId: string,
    conversationVersion: InterviewReportConversation['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interviews/{interviewSlug}/report/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, interviewSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
