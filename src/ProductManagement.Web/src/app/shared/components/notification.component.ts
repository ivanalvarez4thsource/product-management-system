import { Component, input } from '@angular/core';

@Component({
  selector: 'app-notification',
  standalone: true,
  template: `
    @if (message()) {
      <div class="notification" [class.error]="tone() === 'error'" role="status" aria-live="polite">
        {{ message() }}
      </div>
    }
  `,
  styles: [`.notification{padding:.75rem 1rem;border-radius:.5rem;background:#ecfdf5;color:#065f46;border:1px solid #a7f3d0;margin-bottom:1rem}.notification.error{background:#fef2f2;color:#991b1b;border-color:#fecaca}`]
})
export class NotificationComponent {
  readonly message = input<string | null>(null);
  readonly tone = input<'success' | 'error'>('success');
}
