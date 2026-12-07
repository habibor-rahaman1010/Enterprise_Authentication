import { HttpClient, HttpParams } from '@angular/common/http';
import { EMPTY, Observable, expand, reduce } from 'rxjs';
import { PagedQuery, PagedResult } from '../models/paged.models';

/** The API caps pageSize at 100. */
const MAX_PAGE_SIZE = 100;

/** Builds the query string of a paged list request (empty filters are left out). */
export function toPageParams(query: PagedQuery): HttpParams {
  let params = new HttpParams().set('pageNumber', query.pageNumber).set('pageSize', query.pageSize);

  const search = query.search?.trim();
  if (search) {
    params = params.set('search', search);
  }

  if (query.isActive !== null && query.isActive !== undefined) {
    params = params.set('isActive', query.isActive);
  }

  return params;
}

/** GET one page of a paged list endpoint. */
export function getPage<T>(
  http: HttpClient,
  url: string,
  query: PagedQuery,
): Observable<PagedResult<T>> {
  return http.get<PagedResult<T>>(url, { params: toPageParams(query) });
}

/**
 * Loads EVERY item of a paged list endpoint, page by page.
 * Used for drop-downs and the permission matrix, which need the full list.
 */
export function getAllPages<T>(http: HttpClient, url: string, isActive?: boolean): Observable<T[]> {
  const fetchPage = (pageNumber: number) =>
    getPage<T>(http, url, { pageNumber, pageSize: MAX_PAGE_SIZE, isActive: isActive ?? null });

  return fetchPage(1).pipe(
    expand((page) => (page.hasNextPage ? fetchPage(page.pageNumber + 1) : EMPTY)),
    reduce((all, page) => all.concat(page.items), [] as T[]),
  );
}
