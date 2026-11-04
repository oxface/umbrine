import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
const batchPath = (organizationSlug: string, batchId: string) => ({
  path: { organizationSlug, batchId },
});
export const batchesApi = {
  latest: (organizationSlug: string, criterionSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content/batches/latest', {
        params: { ...parameters(organizationSlug), query: { criterionSlug } },
      }),
    ),
  generate: (
    organizationSlug: string,
    body: components['schemas']['GenerateInterviewContentBatch'],
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/interview-content/batches', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  refine: (
    organizationSlug: string,
    batchId: string,
    expectedVersion: number | string,
    instruction: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/batches/{batchId}/refine',
        { params: batchPath(organizationSlug, batchId), body: { expectedVersion, instruction } },
      ),
    ),
  apply: (
    organizationSlug: string,
    batchId: string,
    expectedVersion: number | string,
    selectedIndices: number[],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/batches/{batchId}/apply',
        {
          params: batchPath(organizationSlug, batchId),
          body: { expectedVersion, selectedIndices },
        },
      ),
    ),
  discard: (organizationSlug: string, batchId: string, expectedVersion: number | string) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/batches/{batchId}/discard',
        { params: batchPath(organizationSlug, batchId), body: { expectedVersion, reason: '' } },
      ),
    ),
};
