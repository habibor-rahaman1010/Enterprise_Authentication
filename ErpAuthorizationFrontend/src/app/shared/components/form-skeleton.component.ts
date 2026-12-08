import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Skeleton } from 'primeng/skeleton';

/**
 * Shape of a placeholder form field:
 * - `input`    label + one-line input
 * - `wide`     label + input spanning the whole form grid
 * - `textarea` label + taller input spanning the whole form grid
 * - `toggle`   label + toggle switch
 */
export type FormSkeletonField = 'input' | 'wide' | 'textarea' | 'toggle';

/**
 * Placeholder for form fields while the record being edited loads.
 * Renders its fields directly into the parent's grid / flex layout (host is `display: contents`).
 *
 * ```html
 * @if (loading()) { <app-form-skeleton [fields]="['input', 'input', 'wide', 'toggle']" /> }
 * ```
 */
@Component({
  selector: 'app-form-skeleton',
  imports: [Skeleton],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'contents', 'aria-hidden': 'true' },
  template: `
    @for (field of fields(); track $index) {
      <div
        class="flex flex-col gap-1.5"
        [class.col-span-full]="field === 'wide' || field === 'textarea'"
      >
        <p-skeleton width="6rem" height="0.875rem" />
        @switch (field) {
          @case ('textarea') {
            <p-skeleton width="100%" height="4rem" />
          }
          @case ('toggle') {
            <p-skeleton width="2.5rem" height="1.5rem" borderRadius="1rem" />
          }
          @default {
            <p-skeleton width="100%" height="2.5rem" />
          }
        }
      </div>
    }
  `,
})
export class FormSkeletonComponent {
  readonly fields = input<FormSkeletonField[]>(['input', 'input']);
}
