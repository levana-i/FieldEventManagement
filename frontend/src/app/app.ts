import { Component, effect, inject, untracked } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './auth.service';
import { SignalRService } from './signalr.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    @if (auth.user(); as user) {
      <header>
        <strong>Field Events</strong>
        <span class="spacer"></span>
        <span class="conn" [class]="signalr.status()">{{ connectionLabel() }}</span>
        <span>{{ user.name }} · {{ user.role }}</span>
        <button type="button" (click)="auth.logout()">Log out</button>
      </header>
    }
    <main><router-outlet /></main>
  `,
})
export class App {
  protected auth = inject(AuthService);
  protected signalr = inject(SignalRService);

  constructor() {
    // The SignalR connection exists only while there is a valid session.
    effect(() => {
      const authenticated = this.auth.isAuthenticated();
      untracked(() => (authenticated ? this.signalr.start() : this.signalr.stop()));
    });
  }

  protected connectionLabel() {
    const status = this.signalr.status();
    return status === 'connected' ? 'Connected' : status === 'disconnected' ? 'Disconnected' : 'Reconnecting…';
  }
}
