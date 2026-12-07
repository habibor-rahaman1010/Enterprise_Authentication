export interface PagedQuery {
  pageNumber: number;
  pageSize: number;
  search?: string;
  isActive?: boolean | null;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface AuditLogQuery extends PagedQuery {
  action?: string | null;
  from?: string | null;
  to?: string | null;
}
