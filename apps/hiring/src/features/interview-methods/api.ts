import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type MethodProfile = components['schemas']['InterviewMethodProfile'];
export type MethodScope = 'organization' | 'personal';
const paths = {
  organization: '/api/organizations/{organizationSlug}/hiring/interview-methods/organization',
  personal: '/api/organizations/{organizationSlug}/hiring/interview-methods/personal',
} as const;

export const methodsApi = {
  get: (organizationSlug: string, scope: MethodScope) =>
    unwrap(client.GET(paths[scope], { params: parameters(organizationSlug) })),
  save: (
    organizationSlug: string,
    scope: MethodScope,
    body: components['schemas']['SaveInterviewMethod'],
  ) => unwrap(client.PUT(paths[scope], { params: parameters(organizationSlug), body })),
};
