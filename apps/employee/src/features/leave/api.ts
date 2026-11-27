import { client, parameters } from '@umbrine/api-client';
import type { components, paths } from '@umbrine/api-client/schema';

type Schema = components['schemas'];

type AbsenceWorkspacePath = '/api/organizations/{organizationSlug}/personnel/absences/workspace';
type RequestOptionsPath =
  '/api/organizations/{organizationSlug}/personnel/absences/request-options';

export type AbsenceWorkspace =
  paths[AbsenceWorkspacePath]['get']['responses'][200]['content']['application/json'];
export type AbsenceRequestOptions =
  paths[RequestOptionsPath]['get']['responses'][200]['content']['application/json'];
export type AbsenceDetail = Schema['AbsenceDetail'];
export type AbsencePeriod = Schema['AbsencePeriod'];
export type AbsenceDecision = NonNullable<Schema['AbsenceDecision']>;
export type AssignedAbsence = AbsenceWorkspace['assigned'][number];

export type LeaveApproverSuggestion = Schema['LeaveApproverSuggestion'];

export const leaveApi = {
  record: (organizationSlug: string, id: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/absences/{id}', {
      params: { path: { organizationSlug, id } },
    }),
  assignedAction: (organizationSlug: string, id: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/absences/{id}/assigned-action', {
      params: { path: { organizationSlug, id } },
    }),
  approverSuggestions: (organizationSlug: string, startOn: string, endOn: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/absences/approver-suggestions', {
      params: { path: { organizationSlug }, query: { startOn, endOn } },
    }),
  workspace: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/absences/workspace', {
      params: parameters(organizationSlug),
    }),
  requestOptions: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/absences/request-options', {
      params: parameters(organizationSlug),
    }),
  requestLeave: (organizationSlug: string, personSlug: string, body: Schema['RequestLeave']) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/absences/leave',
      {
        params: { path: { organizationSlug, personSlug } },
        body,
      },
    ),
  reportSickness: (organizationSlug: string, personSlug: string, body: Schema['ReportSickness']) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/absences/sickness',
      {
        params: { path: { organizationSlug, personSlug } },
        body,
      },
    ),
  correctSickness: (organizationSlug: string, id: string, body: Schema['CorrectSickness']) =>
    client.PUT('/api/organizations/{organizationSlug}/personnel/absences/{id}/sickness', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  decideLeave: (organizationSlug: string, id: string, body: Schema['DecideLeave']) =>
    client.POST('/api/organizations/{organizationSlug}/personnel/absences/{id}/leave-decision', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  decideCoverage: (organizationSlug: string, id: string, body: Schema['DecideAbsence']) =>
    client.POST('/api/organizations/{organizationSlug}/personnel/absences/{id}/coverage-decision', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  changeCoverer: (organizationSlug: string, id: string, body: Schema['ChangeLeaveCoverer']) =>
    client.PUT('/api/organizations/{organizationSlug}/personnel/absences/{id}/coverer', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  cancelLeave: (organizationSlug: string, id: string, body: Schema['CancelLeave']) =>
    client.POST('/api/organizations/{organizationSlug}/personnel/absences/{id}/cancel', {
      params: { path: { organizationSlug, id } },
      body,
    }),
};
