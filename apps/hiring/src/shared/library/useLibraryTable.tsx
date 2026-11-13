export { useLibraryTable } from '@umbrine/ui/hooks/use-library-table';
export type { LibraryTable } from '@umbrine/ui/hooks/use-library-table';
import type { LibrarySummary as Summary } from '@umbrine/ui/hooks/use-library-table';
export type LibrarySummary = Summary & {
  questionCount?: number | string;
  exerciseCount?: number | string;
};
