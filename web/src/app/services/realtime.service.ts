import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export interface ListingEvent {
  id: number;
  title: string;
  price: number;
  districtId: number;
}

export interface ListingDeletedEvent {
  id: number;
  title: string;
}

export interface StatsEvent {
  total: number;
  at: string;
}

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private auth = inject(AuthService);
  private hub?: HubConnection;
  private currentDistrict: number | null = null;

  readonly connected = signal(false);
  readonly total = signal<number | null>(null);
  readonly created = signal<ListingEvent | null>(null);
  readonly updated = signal<{ listing: ListingEvent; at: number } | null>(null);
  readonly deleted = signal<{ id: number; title: string; at: number } | null>(null);
  readonly reconnected = signal(0);

  start(): void {
    // Хаб защищён [Authorize]: подключаемся, только если пользователь вошёл
    if (!this.auth.isLoggedIn()) {
      this.stop();
      return;
    }

    if (this.hub) {
      if (this.hub.state === HubConnectionState.Disconnected) {
        this.hub.start()
          .then(() => this.connected.set(true))
          .catch(e => console.error('SignalR:', e));
      }
      return;
    }

    const districtQuery = this.currentDistrict ? `?district=${this.currentDistrict}` : '';

    this.hub = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/hubs/listings${districtQuery}`, {
        accessTokenFactory: () => this.auth.getToken() ?? '',
      })
      .withAutomaticReconnect()
      .build();

    this.hub.on('ListingCreated', (l: ListingEvent) => this.created.set(l));
    this.hub.on('ListingUpdated', (l: ListingEvent) =>
      this.updated.set({ listing: l, at: Date.now() })
    );
    this.hub.on('ListingDeleted', (d: ListingDeletedEvent) =>
      this.deleted.set({ id: d.id, title: d.title, at: Date.now() })
    );
    this.hub.on('Stats', (s: StatsEvent) => this.total.set(s.total));

    this.hub.onreconnecting(() => this.connected.set(false));
    this.hub.onreconnected(() => {
      this.connected.set(true);
      this.reconnected.update(n => n + 1);
      if (this.hub?.state === HubConnectionState.Connected) {
        this.hub.invoke('SetDistrictFilter', this.currentDistrict).catch(() => {});
      }
    });
    this.hub.onclose(() => this.connected.set(false));

    this.hub.start()
      .then(() => this.connected.set(true))
      .catch(e => console.error('SignalR:', e));
  }

  stop(): void {
    if (!this.hub) return;
    const conn = this.hub;
    this.hub = undefined;
    this.connected.set(false);
    conn.stop().catch(() => {});
  }

  async setDistrictFilter(districtId: number | null): Promise<void> {
    this.currentDistrict = districtId;
    if (this.hub?.state === HubConnectionState.Connected) {
      await this.hub.invoke('SetDistrictFilter', districtId).catch(() => {});
    }
  }
}
