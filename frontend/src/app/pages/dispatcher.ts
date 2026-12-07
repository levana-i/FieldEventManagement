import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { environment } from '../../environments/environment';
import { EventSummary } from '../models';
import { SignalRService } from '../signalr.service';

@Component({
  selector: 'app-dispatcher',
  imports: [RouterLink, DatePipe],
  template: `
    <h1>Active events</h1>

    @if (toasts().length) {
      <div class="toasts">
        @for (toast of toasts(); track toast.id) {
          <div class="toast">New event: <strong>{{ toast.title }}</strong> ({{ toast.source }})</div>
        }
      </div>
    }

    @if (error()) {
      <p class="error">{{ error() }}</p>
    }

    <table>
      <thead>
        <tr><th>Title</th><th>Source</th><th>Location</th><th>Priority</th><th>Status</th><th>Assigned technician</th><th>Created</th></tr>
      </thead>
      <tbody>
        @for (event of events(); track event.id) {
          <tr>
            <td><a [routerLink]="['/events', event.id]">{{ event.title }}</a></td>
            <td>{{ event.source }}</td>
            <td>{{ event.location }}</td>
            <td>{{ event.priority }}</td>
            <td>{{ event.status }}</td>
            <td>{{ event.assignedTechnicianName ?? 'Unassigned' }}</td>
            <td>{{ event.createdAt | date: 'medium' }}</td>
          </tr>
        } @empty {
          <tr><td colspan="7" class="empty">{{ loading() ? 'Loading…' : 'No active events. Send a sample event with agent/scripts/Send-TestEvent.ps1.' }}</td></tr>
        }
      </tbody>
    </table>
  `,
})
export class Dispatcher {
  private http = inject(HttpClient);
  private signalr = inject(SignalRService);

  protected events = signal<EventSummary[]>([]);
  protected toasts = signal<{ id: string; title: string; source: string }[]>([]);
  protected loading = signal(true);
  protected error = signal('');

  private loadRequest?: Subscription;

  constructor() {
    const destroyRef = inject(DestroyRef);
    const timers = new Set<ReturnType<typeof setTimeout>>();
    destroyRef.onDestroy(() => timers.forEach(clearTimeout));

    this.load();

    this.signalr.eventCreated$.pipe(takeUntilDestroyed()).subscribe((event) => {
      this.toasts.update((list) => (list.some((t) => t.id === event.id) ? list : [...list, event]));
      const timer = setTimeout(() => this.toasts.update((list) => list.filter((t) => t.id !== event.id)), 8000);
      timers.add(timer);
      this.load();
    });
    this.signalr.reconnected$.pipe(takeUntilDestroyed()).subscribe(() => this.load());
  }

  /** Replaces the whole list with the server's, so the same event can never appear twice. */
  private load() {
    this.loadRequest?.unsubscribe();
    this.loadRequest = this.http.get<EventSummary[]>(`${environment.apiUrl}/api/events/active`).subscribe({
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
