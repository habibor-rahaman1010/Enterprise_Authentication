import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Skeleton } from 'primeng/skeleton';

/**
 * Shape of a placeholder table cell:
 * - `text`    a line of text (width varies from cell to cell, like real data)
 * - `mono`    a thinner line, for codes / permission keys
 * - `stacked` a text line with a mono line below it
 * - `pill`    a p-tag
 * - `checkbox`, `select`
 * - `buttons` round icon buttons (`count` of them)
 */
export type SkeletonCellKind =
  'text' | 'mono' | 'stacked' | 'pill' | 'checkbox' | 'select' | 'buttons';

const TEXT_WIDTHS = ['75%', '55%', '85%', '62%', '48%', '70%', '80%', '58%'];
let sequence = 0;

/**
 * A table cell (`<td>`) filled with a PrimeNG skeleton. It is attached to the <td> itself, so PrimeNG's
 * `tbody > tr > td` styles still apply. Use inside a p-table `#loadingbody` template:
 *
 * ```html
 * <ng-template #loadingbody>
 *   @for (row of list.skeletonRows(); track row) {
 *     <tr><td appSkeletonCell="mono"></td><td appSkeletonCell></td><td appSkeletonCell="pill"></td></tr>
 *   }
 * </ng-template>
 * ```
 */
@Component({
  selector: 'td[appSkeletonCell]',
  imports: [Skeleton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true' },
  template: `
    @switch (kind()) {
      @case ('mono') {
        <p-skeleton [width]="width" height="0.75rem" />
      }
      @case ('stacked') {
        <div class="flex flex-col gap-1.5">
          <p-skeleton [width]="width" height="1rem" />
          <p-skeleton width="80%" height="0.75rem" />
        </div>
      }
      @case ('pill') {
        <p-skeleton width="4.5rem" height="1.5rem" borderRadius="1rem" />
      }
      @case ('checkbox') {
        <p-skeleton size="1.25rem" />
      }
      @case ('select') {
        <p-skeleton width="100%" height="2rem" />
      }
      @case ('buttons') {
        <div class="flex gap-2">
          @for (b of buttons(); track b) {
            <p-skeleton shape="circle" size="2rem" />
          }
        </div>
      }
      @default {
        <p-skeleton [width]="width" height="1rem" />
      }
    }
  `,
})
export class SkeletonCellComponent {
  readonly kind = input<SkeletonCellKind, SkeletonCellKind | ''>('text', {
    alias: 'appSkeletonCell',
    transform: (v) => v || 'text',
  });
  /** Number of round buttons for `buttons`. */
  readonly count = input(1);

  protected readonly width = TEXT_WIDTHS[sequence++ % TEXT_WIDTHS.length];
  protected buttons(): number[] {
    return Array.from({ length: this.count() }, (_, i) => i);
  }
}
