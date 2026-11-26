import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type StructureDefinition = components['schemas']['StructureDefinition'];
export type StructureDefinitionKind = components['schemas']['StructureDefinitionKind'];
export type StructureWorkspace = components['schemas']['OrganizationStructureWorkspace'];
export type StructureVersion = StructureWorkspace['version'];
export type UnitManagementEntry = components['schemas']['UnitManagementEntry'];
export type UnitLeadAssignment = components['schemas']['UnitLeadAssignment'];
export type ScheduleUnitLead = components['schemas']['ScheduleUnitLead'];

export function currentUnitLead(lead: UnitLeadAssignment, today: string) {
  return !lead.cancelledAt && lead.startsOn <= today && (!lead.endsOn || lead.endsOn >= today);
}

export const structureApi = {
  unitManagement: (organizationSlug: string, unitId: string) =>
    client.GET('/api/organizations/{organizationSlug}/personnel/units/{unitId}/management', {
      params: { path: { organizationSlug, unitId } },
    }),
  read: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/structure', {
      params: parameters(organizationSlug),
    }),
  create: (organizationSlug: string, body: components['schemas']['CreateStructureDefinition']) =>
    client.POST('/api/organizations/{organizationSlug}/structure/definitions', {
      params: parameters(organizationSlug),
      body,
    }),
  revise: (
    organizationSlug: string,
    id: string,
    body: components['schemas']['ReviseStructureDefinition'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/structure/definitions/{id}', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  archive: (organizationSlug: string, id: string, expectedVersion: StructureVersion) =>
    client.POST('/api/organizations/{organizationSlug}/structure/definitions/{id}/archive', {
      params: { path: { organizationSlug, id } },
      body: { expectedVersion },
    }),
  leadCandidates: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/structure/unit-lead-candidates', {
      params: parameters(organizationSlug),
    }),
  scheduleLead: (organizationSlug: string, id: string, body: ScheduleUnitLead) =>
    client.POST('/api/organizations/{organizationSlug}/structure/definitions/{id}/unit-leads', {
      params: { path: { organizationSlug, id } },
      body,
    }),
  endLead: (
    organizationSlug: string,
    id: string,
    assignmentId: string,
    body: components['schemas']['EndUnitLead'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/structure/definitions/{id}/unit-leads/{assignmentId}/end',
      {
        params: { path: { organizationSlug, id, assignmentId } },
        body,
      },
    ),
  cancelLead: (
    organizationSlug: string,
    id: string,
    assignmentId: string,
    expectedVersion: StructureVersion,
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/structure/definitions/{id}/unit-leads/{assignmentId}/cancel',
      {
        params: { path: { organizationSlug, id, assignmentId } },
        body: { expectedVersion },
      },
    ),
};

export const kindLabels = {
  BusinessUnit: 'structure.businessUnit',
  Department: 'structure.department',
  Location: 'structure.location',
} as const satisfies Record<StructureDefinitionKind, string>;
