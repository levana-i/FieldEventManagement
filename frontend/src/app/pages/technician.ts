import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpClient } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { environment } from '../../environments/environment';
import { EventSummary } from '../models';
import { SignalRService } from '../signalr.service';

@Component({
  selector: 'app-technician',
  imports: [RouterLink, DatePipe],
  template: `
    <h1>My assigned events</h1>

    @if (toasts().length) {
      <div class="toasts">
        @for (toast of toasts(); track toast.id) {
          <div class="toast">Assigned to you: <strong>{{ toast.title }}</strong></div>
        }
      </div>
    }

    @if (error()) {
      <p class="error">{{ error() }}</p>
    }

    <table>
      <thead>
        <tr><th>Title</th><th>Source</th><th>Location</th><th>Priority</th><th>Status</th><th>Created</th></tr>
      </thead>
      <tbody>
        @for (event of events(); track event.id) {
          <tr>
            <td><a [routerLink]="['/events', event.id]">{{ event.title }}</a></td>
            <td>{{ event.source }}</td>
            <td>{{ event.location }}</td>
            <td>{{ event.priority }}</td>
            <td>{{ event.status }}</td>
            <td>{{ event.createdAt | date: 'medium' }}</td>
          </tr>
        } @empty {
          <tr><td colspan="6" class="empty">{{ loading() ? 'Loading…' : 'No events are assigned to you yet. A dispatcher assigns events from the dispatcher screen.' }}</td></tr>
        }
      </tbody>
    </table>
  `,
})
export class Technician {
  private http = inject(HttpClient);
  private signalr = inject(SignalRService);

  protected events = signal<EventSummary[]>([]);
  protected toasts = signal<{ id: string; title: string }[]>([]);
  protected loading = signal(true);
  protected error = signal('');

  private loadRequest?: Subscription;

  constructor() {
    const timers = new Set<ReturnType<typeof setTimeout>>();
    inject(DestroyRef).onDestroy(() => timers.forEach(clearTimeout));

    this.load();

    this.signalr.eventAssigned$.pipe(takeUntilDestroyed()).subscribe((event) => {
      this.toasts.update((list) => (list.some((t) => t.id === event.id) ? list : [...list, event]));
      timers.add(setTimeout(() => this.toasts.update((list) => list.filter((t) => t.id !== event.id)), 8000));
      this.load();
    });
    this.signalr.reconnected$.pipe(takeUntilDestroyed()).subscribe(() => this.load());
  }

  private load() {
    this.loadRequest?.unsubscribe();
    this.loadRequest = this.http.get<EventSummary[]>(`${environment.apiUrl}/api/events/assigned`).subscribe({
      next: (events) => {
        this.events.set(events);
        this.loading.set(false);
        this.error.set('');
      },
      error: () => {
        this.loading.set(false);
        this.error.set('Could not load events.');
      },
    });
  }
}
