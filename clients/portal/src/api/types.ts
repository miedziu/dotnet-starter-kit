/**
 * Shared API envelope types.
 *
 * The API returns paged collections in this shape for every list endpoint.
 * Kept in one place so feature modules don't import each other just for a type.
 */
export type PagedResponse<T> = {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};
