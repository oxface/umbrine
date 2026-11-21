import type { ComponentType } from 'react';
import type { Objective } from './api';

export type ReviewAssistant = ComponentType<{
  organizationSlug: string;
  userId: string;
  objective: Objective;
  scope: { kind: 'own'; purpose: 'Completion' } | { kind: 'assigned' };
  sourceVersion: string;
  disabled: boolean;
  onApplying: (busy: boolean) => void;
  onApplied: (comment: string | null) => Promise<unknown>;
}>;
