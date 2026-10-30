import { createFileRoute } from '@tanstack/react-router';
import { AllowanceView } from '@/features/allowances/AllowanceView';

export const Route = createFileRoute('/_authenticated/installation')({ component: AllowanceView });
