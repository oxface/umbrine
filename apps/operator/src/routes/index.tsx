import { createFileRoute } from '@tanstack/react-router';
import { OrganizationsView } from '@/features/organizations/OrganizationsView';

export const Route = createFileRoute('/')({ component: OrganizationsView });
