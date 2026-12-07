import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([{ path: 'login', children: [] }])] });
  });

  it('starts logged out without a stored session', () => {
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
  });

  it('ignores an expired stored session', () => {
    sessionStorage.setItem('session', JSON.stringify({
      accessToken: 't', expiresAt: new Date(Date.now() - 1000).toISOString(),
      user: { id: '1', username: 'u', name: 'U', role: 'Dispatcher' },
    }));
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
  });

  it('restores a valid stored session and clears it on logout', () => {
    sessionStorage.setItem('session', JSON.stringify({
      accessToken: 't', expiresAt: new Date(Date.now() + 60_000).toISOString(),
      user: { id: '1', username: 'u', name: 'U', role: 'Technician' },
    }));
    const auth = TestBed.inject(AuthService);
    expect(auth.user()?.role).toBe('Technician');

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem('session')).toBeNull();
  });
});
