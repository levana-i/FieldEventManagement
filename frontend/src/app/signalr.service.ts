import { Injectable, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../environments/environment';
import { EventAssigned, EventCreated } from './models';
import { AuthService } from './auth.service';

export type ConnectionStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

@Injectable({ providedIn: 'root' })
export class SignalRService {
  readonly status = signal<ConnectionStatus>('disconnected');
  readonly eventCreated$ = new Subject<EventCreated>();
  /** Sent only to the technician an event was assigned to. */
  readonly eventAssigned$ = new Subject<EventAssigned>();
  /** Emitted when the connection is back after having been lost: views should reload their data. */
  readonly reconnected$ = new Subject<void>();

  private connection: HubConnection | null = null;
  private retryTimer: ReturnType<typeof setTimeout> | null = null;
  private wasLost = false;

  constructor(private auth: AuthService) {}

  start() {
    if (this.connection) return;

    const connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/hubs/notifications`, { accessTokenFactory: () => this.auth.token() ?? '' })
      .withAutomaticReconnect()
      .build();
    this.connection = connection;

    connection.on('eventCreated', (event: EventCreated) => this.eventCreated$.next(event));
    connection.on('eventAssigned', (event: EventAssigned) => this.eventAssigned$.next(event));
    connection.onreconnecting(() => {
      this.wasLost = true;
      this.status.set('reconnecting');
    });
    connection.onreconnected(() => this.connected());
    connection.onclose(() => {
      if (this.connection !== connection) return; // closed by stop()
      this.wasLost = true;
      this.status.set('disconnected');
      this.scheduleRetry(connection);
    });

    this.connect(connection);
  }

  stop() {
    const connection = this.connection;
    this.connection = null;
    if (this.retryTimer) clearTimeout(this.retryTimer);
    this.retryTimer = null;
    this.wasLost = false;
    this.status.set('disconnected');
    connection?.stop();
  }

  private async connect(connection: HubConnection) {
    this.status.set('connecting');
    try {
      await connection.start();
      if (this.connection !== connection) return await connection.stop(); // stopped while connecting
      this.connected();
    } catch {
      if (this.connection !== connection) return;
      this.wasLost = true;
      this.status.set('disconnected');
      this.scheduleRetry(connection);
    }
  }

  /** Automatic reconnect gives up (or the first start failed): try again every 10 seconds while logged in. */
  private scheduleRetry(connection: HubConnection) {
    if (this.retryTimer) return;
    this.retryTimer = setTimeout(() => {
      this.retryTimer = null;
      if (this.connection === connection && this.auth.isAuthenticated()) this.connect(connection);
    }, 10_000);
  }

  private connected() {
    this.status.set('connected');
    if (this.wasLost) {
      this.wasLost = false;
      this.reconnected$.next();
    }
  }
}
