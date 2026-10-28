import {
  tableFeatures,
  rowSortingFeature,
  rowPaginationFeature,
  columnVisibilityFeature,
  columnOrderingFeature,
  createSortedRowModel,
  createPaginatedRowModel,
  sortFn_text,
} from '@tanstack/react-table';

// Complete, authorized arrays only. Server-paged collections need their own row-model setup.
export const collectionTableFeatures = tableFeatures({
  rowSortingFeature,
  rowPaginationFeature,
  columnVisibilityFeature,
  columnOrderingFeature,
  sortedRowModel: createSortedRowModel(),
  paginatedRowModel: createPaginatedRowModel(),
  sortFns: { text: sortFn_text },
});

export type CollectionTableFeatures = typeof collectionTableFeatures;
