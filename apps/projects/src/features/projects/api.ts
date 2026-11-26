import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schemas = components['schemas'];
export type ProjectCatalogue = Schemas['ProjectCatalogue'];
export type Project = Schemas['Project'];
export type ProjectArticle = Schemas['ProjectArticle'];
export type ProjectTimeReportReviewer = Schemas['ProjectTimeReportReviewer'];
export type ConfigureProjectTimeReportReviewer = Schemas['ConfigureProjectTimeReportReviewer'];
export type ConfigureProjectOvertimeApprover = Schemas['ConfigureProjectOvertimeApprover'];
export type ProjectAssignmentCandidate = Schemas['ProjectAssignmentCandidate'];
export type ProjectAssignment = Schemas['ProjectAssignment'];
export type CreateProject = Schemas['CreateProject'];
export type CreateProjectAssignment = Schemas['CreateProjectAssignment'];

export const projectsApi = {
  manager: (organizationSlug: string, projectId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/manager', {
      params: { path: { organizationSlug, projectId } },
    }),
  configureManager: (
    organizationSlug: string,
    projectId: string,
    body: Schemas['ConfigureProjectManager'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/{projectId}/manager', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  overtimeApprover: (organizationSlug: string, projectId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/overtime-approver', {
      params: { path: { organizationSlug, projectId } },
    }),
  configureOvertimeApprover: (
    organizationSlug: string,
    projectId: string,
    body: ConfigureProjectOvertimeApprover,
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/{projectId}/overtime-approver', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  catalogue: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/catalogue', {
      params: parameters(organizationSlug),
    }),
  createCustomerAccount: (organizationSlug: string, name: string) =>
    client.POST('/api/organizations/{organizationSlug}/projects/customer-accounts', {
      params: parameters(organizationSlug),
      body: { name },
    }),
  createProject: (organizationSlug: string, body: CreateProject) =>
    client.POST('/api/organizations/{organizationSlug}/projects', {
      params: parameters(organizationSlug),
      body,
    }),
  renameProject: (organizationSlug: string, projectId: string, body: Schemas['RenameProject']) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/{projectId}/name', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  addArticle: (organizationSlug: string, projectId: string, body: Schemas['AddProjectArticle']) =>
    client.POST('/api/organizations/{organizationSlug}/projects/{projectId}/articles', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  renameArticle: (
    organizationSlug: string,
    projectId: string,
    articleId: string,
    body: Schemas['RenameProjectArticle'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/projects/{projectId}/articles/{articleId}/name',
      {
        params: { path: { organizationSlug, projectId, articleId } },
        body,
      },
    ),
  reviewerCandidates: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/reviewer-candidates', {
      params: parameters(organizationSlug),
    }),
  timeReportReviewer: (organizationSlug: string, projectId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/time-report-reviewer', {
      params: { path: { organizationSlug, projectId } },
    }),
  configureTimeReportReviewer: (
    organizationSlug: string,
    projectId: string,
    body: ConfigureProjectTimeReportReviewer,
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/{projectId}/time-report-reviewer', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  assignments: (organizationSlug: string, projectId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/assignments', {
      params: { path: { organizationSlug, projectId } },
    }),
  assignmentCandidates: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/assignment-candidates', {
      params: parameters(organizationSlug),
    }),
  createAssignment: (organizationSlug: string, projectId: string, body: CreateProjectAssignment) =>
    client.POST('/api/organizations/{organizationSlug}/projects/{projectId}/assignments', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  endAssignment: (
    organizationSlug: string,
    projectId: string,
    assignmentId: string,
    endsOn: string,
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/projects/{projectId}/assignments/{assignmentId}/end',
      {
        params: { path: { organizationSlug, projectId, assignmentId } },
        body: { endsOn },
      },
    ),
};
