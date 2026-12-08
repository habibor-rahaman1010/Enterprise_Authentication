import { DestroyRef, computed, inject, signal } from '@angular/core';
import { Observable, Subscription, finalize } from 'rxjs';
import type { TableLazyLoadEvent } from 'primeng/table';
import { PagedQuery, PagedResult } from '../models/paged.models';

/** Maximum number of skeleton rows shown while a table loads. */
export const MAX_SKELETON_ROWS = 10;

/** `[0, 1, ..., n-1]` for `@for` loops in a table's #loadingbody template. */
export function skeletonRowsFor(count: number): number[] {
  return Array.from({ length: Math.min(Math.max(count, 1), MAX_SKELETON_ROWS) }, (_, i) => i);
}

/**
 * Signal-based state holder for a server-side paginated PrimeNG table (<p-table [lazy]="true">).
 * Generic over the query type so screens can add their own filters (e.g. audit log: action, date range).
 * Call inside an injection context (component field initializer).
 */
export function pagedList<T, Q extends PagedQuery = PagedQuery>(
  fetcher: (query: Q) => Observable<PagedResult<T>>,
  initial: Partial<Q> = {},
) {
  const destroyRef = inject(DestroyRef);
  const items = signal<T[]>([]);
  const totalCount = signal(0);
  const loading = signal(false);
  const query = signal<Q>({
    pageNumber: 1,
    pageSize: 10,
    search: '',
    isActive: null,
    ...initial,
  } as Q);
  const first = computed(() => (query().pageNumber - 1) * query().pageSize);
  let subscription: Subscription | undefined;

  const load = (): void => {
    subscription?.unsubscribe(); // newest request wins
    loading.set(true);
    subscription = fetcher(query())
      .pipe(finalize(() => loading.set(false)))
      .subscribe({
        next: (result) => {
          items.set(result.items);
          totalCount.set(result.totalCount);
          // The last row of the last page was deleted/filtered away -> go back one page.
          if (result.items.length === 0 && result.totalCount > 0 && query().pageNumber > 1) {
            query.update((q) => ({ ...q, pageNumber: q.pageNumber - 1 }));
            load();
          }
        },
        error: () => undefined, // toast shown by errorInterceptor
      });
  };
  destroyRef.onDestroy(() => subscription?.unsubscribe());

  /** Rows to render: empty while loading so the table shows only its skeleton (#loadingbody). */
  const displayItems = computed(() => (loading() ? [] : items()));
  /** One entry per skeleton row: as many as the page holds, capped so the table does not jump. */
  const skeletonRows = computed(() => skeletonRowsFor(query().pageSize));

  return {
    items,
    displayItems,
    skeletonRows,
    totalCount,
    loading,
    query,
    first,
    load,
    onLazyLoad(event: TableLazyLoadEvent): void {
      const rows = event.rows ?? query().pageSize;
      const start = event.first ?? 0;
      query.update((q) => ({ ...q, pageSize: rows, pageNumber: Math.floor(start / rows) + 1 }));
      load();
    },
    /** Changes filters and goes back to page 1. */
    setFilters(patch: Partial<Q>): void {
      query.update((q) => ({ ...q, ...patch, pageNumber: 1 }));
      load();
    },
  };
}
