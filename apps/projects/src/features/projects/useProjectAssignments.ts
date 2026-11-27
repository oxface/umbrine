import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { participationApi, type AssignProjectTeamMembers } from './participation-api';
import { projectsApi, type CreateProjectAssignment, type ProjectAssignment } from './api';

const inlineErrors = { errorDisplay: 'inline' } as const;

export function assignmentsKey(userId: string, organizationSlug: string, projectId: string) {
  return ['project-assignments', userId, organizationSlug, projectId];
}

export function useAssignmentCandidates(organizationSlug: string, enabled = true) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['project-assignment-candidates', user.id, organizationSlug],
    queryFn: () => projectsApi.assignmentCandidates(organizationSlug),
    enabled,
    retry: false,
    meta: inlineErrors,
  });
}

export function useProjectAssignments(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: assignmentsKey(user.id, organizationSlug, projectId),
    queryFn: () => projectsApi.assignments(organizationSlug, projectId),
    retry: false,
    meta: inlineErrors,
  });
}

function useAssignmentRefresh(organizationSlug: string, projectId: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const key = assignmentsKey(user.id, organizationSlug, projectId);
  const refresh = () => client.invalidateQueries({ queryKey: key });

  async function acknowledge(assignment: ProjectAssignment) {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData<ProjectAssignment[]>(key, (records) => {
      if (!records) return undefined;
      if (records.some((record) => record.id === assignment.id)) {
        return records.map((record) => (record.id === assignment.id ? assignment : record));
      }

      return [...records, assignment];
    });
    await refresh();
  }

  return { acknowledge, refresh };
}

export function useCreateAssignment(organizationSlug: string, projectId: string) {
  const { acknowledge } = useAssignmentRefresh(organizationSlug, projectId);
  return useMutation({
    mutationFn: (body: CreateProjectAssignment) =>
      projectsApi.createAssignment(organizationSlug, projectId, body),
    onSuccess: acknowledge,
    meta: inlineErrors,
  });
}

export function useEndAssignment(
  organizationSlug: string,
  projectId: string,
  assignmentId: string,
) {
  const { acknowledge, refresh } = useAssignmentRefresh(organizationSlug, projectId);
  return useMutation({
    mutationFn: (endsOn: string) =>
      projectsApi.endAssignment(organizationSlug, projectId, assignmentId, endsOn),
    onSuccess: acknowledge,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return refresh();
    },
    meta: inlineErrors,
  });
}

export function useAssignTeamMembers(organizationSlug: string, projectId: string) {
  const { refresh } = useAssignmentRefresh(organizationSlug, projectId);
  const client = useQueryClient();
  return useMutation({
    mutationFn: (body: AssignProjectTeamMembers) =>
      participationApi.assignTeamMembers(organizationSlug, projectId, body),
    onSuccess: refresh,
    onError: (error) => {
      if (error instanceof ApiError && [404, 409].includes(error.status)) {
        return client.invalidateQueries({ queryKey: ['project-teams'] });
      }
    },
    meta: inlineErrors,
  });
}
