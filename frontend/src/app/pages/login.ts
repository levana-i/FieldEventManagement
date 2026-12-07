import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../auth.service';

@Component({
  selector: 'app-login',
  template: `
    <form class="card login" (submit)="submit($event, username.value, password.value)">
      <h1>Sign in</h1>
      <label>Username <input #username autocomplete="username" required /></label>
      <label>Password <input #password type="password" autocomplete="current-password" required /></label>
      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      <button type="submit" [disabled]="busy()">Sign in</button>
    </form>
  `,
})
export class Login {
  private auth = inject(AuthService);
  private router = inject(Router);
  protected error = signal('');
  protected busy = signal(false);

  constructor() {
    if (this.auth.isAuthenticated()) this.router.navigateByUrl(this.auth.homeUrl());
  }

  protected submit(event: Event, username: string, password: string) {
    event.preventDefault();
    this.busy.set(true);
    this.error.set('');
    this.auth.login(username, password).subscribe({
      next: () => this.router.navigateByUrl(this.auth.homeUrl()),
      error: (e) => {
        this.busy.set(false);
        this.error.set(e.status === 401 ? 'Invalid username or password.' : 'Cannot reach the server.');
      },
    });
  }
}
