import { createFileRoute } from '@tanstack/react-router';
import { HelpView } from '@/features/help/HelpView';

export const Route = createFileRoute('/')({ component: HelpView });
