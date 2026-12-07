import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from '../auth.service';
import { EventDetail, Technician } from '../models';

@Component({
  selector: 'app-event-details',
  imports: [RouterLink, DatePipe],
  template: `
    <p><a [routerLink]="auth.homeUrl()">← Back</a></p>

    @if (notFound()) {
      <p class="error">Event not found.</p>
    } @else if (error()) {
      <p class="error">{{ error() }}</p>
    } @else if (event(); as e) {
      <h1>{{ e.title }}</h1>
      <dl class="card">
        <dt>Status</dt><dd>{{ e.status }}</dd>
        <dt>Priority</dt><dd>{{ e.priority }}</dd>
        <dt>Source</dt><dd>{{ e.source }} ({{ e.externalId }})</dd>
        <dt>Location</dt><dd>{{ e.location || '—' }}</dd>
        <dt>Assigned technician</dt><dd>{{ e.assignedTechnicianName ?? 'Unassigned' }}</dd>
        <dt>Created</dt><dd>{{ e.createdAt | date: 'medium' }}</dd>
        <dt>Description</dt><dd>{{ e.description || '—' }}</dd>
      </dl>

      @if (auth.user()?.role === 'Dispatcher') {
        <h2>Assignment</h2>
        <div class="actions">
          <select #technician [disabled]="e.status !== 'New'" aria-label="Technician"
                  (change)="selectedTechnicianId.set(technician.value)">
            <option value="">Select technician…</option>
            @for (t of technicians(); track t.id) {
              <option [value]="t.id">{{ t.displayName }}</option>
            }
          </select>
          <button type="button" [disabled]="e.status !== 'New' || !selectedTechnicianId() || assigning()"
                  (click)="assign(e, selectedTechnicianId())">Assign</button>
        </div>
        @if (e.status !== 'New') {
          <p class="note">Only New events can be assigned.</p>
        }
        @if (assignError()) {
          <p class="error">{{ assignError() }}</p>
        }
      } @else {
        <p class="assigned-to">Assigned to: <strong>{{ e.assignedTechnicianName ?? 'Unassigned' }}</strong></p>
      }

      <h2>Status history</h2>
      <table>
        <thead><tr><th>When</th><th>From</th><th>To</th><th>By</th></tr></thead>
        <tbody>
          @for (h of e.statusHistory; track $index) {
            <tr><td>{{ h.timestamp | date: 'medium' }}</td><td>{{ h.previousStatus }}</td><td>{{ h.newStatus }}</td><td>{{ h.changedByName ?? 'Unknown user' }}</td></tr>
          } @empty {
            <tr><td colspan="4" class="empty">No status changes yet.</td></tr>
          }
        </tbody>
      </table>

      <h2>Reassignment history</h2>
      <table>
        <thead><tr><th>When</th><th>From technician</th><th>To technician</th><th>By</th></tr></thead>
        <tbody>
          @for (r of e.reassignmentHistory; track $index) {
            <tr><td>{{ r.timestamp | date: 'medium' }}</td><td>{{ r.previousTechnicianName ?? 'Unknown user' }}</td><td>{{ r.newTechnicianName ?? 'Unknown user' }}</td><td>{{ r.changedByName ?? 'Unknown user' }}</td></tr>
          } @empty {
            <tr><td colspan="4" class="empty">No reassignments.</td></tr>
          }
        </tbody>
      </table>

      <details class="planned">
        <summary>Planned actions (not implemented in this exercise)</summary>
        <p class="note">The backend endpoints for these actions return 501 Not Implemented.</p>
        <div class="actions">
          @if (auth.user()?.role === 'Dispatcher') {
            <button type="button" disabled title="Not implemented">Reassign</button>
            <button type="button" disabled title="Not implemented">Update priority</button>
          } @else {
            <button type="button" disabled title="Not implemented">Add comment</button>
          }
          <button type="button" disabled title="Not implemented">Update status</button>
          <button type="button" disabled title="Not implemented">Close</button>
          <button type="button" disabled title="Not implemented">Cancel</button>
        </div>
      </details>
    } @else {
      <p>Loading…</p>
    }
  `,
})
export class EventDetails {
  protected auth = inject(AuthService);
  private http = inject(HttpClient);

  protected event = signal<EventDetail | null>(null);
  protected technicians = signal<Technician[]>([]);
  protected notFound = signal(false);
  protected error = signal('');
  protected selectedTechnicianId = signal('');
  protected assigning = signal(false);
  protected assignError = signal('');

  private id = '';
  private loadRequest?: Subscription;

  constructor() {
    if (this.auth.user()?.role === 'Dispatcher') {
      this.http.get<Technician[]>(`${environment.apiUrl}/api/technicians`).subscribe((t) => this.technicians.set(t));
    }

    inject(ActivatedRoute)
      .paramMap.pipe(takeUntilDestroyed())
      .subscribe((params) => {
        this.id = params.get('id') ?? '';
        this.event.set(null);
        this.assignError.set('');
        this.load();
      });
  }

  protected assign(event: EventDetail, technicianId: string) {
    this.assigning.set(true);
    this.assignError.set('');
    this.http
      .post(`${environment.apiUrl}/api/events/${event.id}/assign`, { technicianId, rowVersion: event.rowVersion })
      .subscribe({
        next: () => {
          this.assigning.set(false);
          this.selectedTechnicianId.set('');
          this.load();
        },
        error: (e) => {
          this.assigning.set(false);
          this.assignError.set(e.error?.detail ?? 'Could not assign the event.');
          if (e.status === 409) this.load(); // show the current state
        },
      });
  }

  private load() {
    this.loadRequest?.unsubscribe();
    this.notFound.set(false);
    this.error.set('');
    this.loadRequest = this.http.get<EventDetail>(`${environment.apiUrl}/api/events/${this.id}`).subscribe({
      next: (event) => this.event.set(event),
      error: (e) => (e.status === 404 ? this.notFound.set(true) : this.error.set('Could not load the event.')),
    });
  }
}
