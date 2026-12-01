import { HttpClient } from '@angular/common/http';
import { computed, effect, inject, Injectable, OnDestroy, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../auth/api-base-url.token';
import { AuthService } from '../auth/auth.service';
import { NotificationItem, PaginatedNotifications } from './notification.models';

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);
  private readonly auth = inject(AuthService);

  private hubConnection: signalR.HubConnection | null = null;
  private pollIntervalId: any = null;

  // Reactive state signals
  readonly unreadCount = signal<number>(0);
  readonly recentNotifications = signal<NotificationItem[]>([]);
  readonly isConnected = signal<boolean>(false);
  readonly hasUnread = computed(() => this.unreadCount() > 0);

  constructor() {
    // Automatically connect/disconnect based on user auth state
    effect(() => {
      const user = this.auth.user();
      if (user && !user.mustChangePassword) {
        this.initialize();
      } else {
        this.disconnect();
      }
    });
  }

  ngOnDestroy(): void {
    this.disconnect();
  }

  private async initialize(): Promise<void> {
    await this.refreshUnreadCount();
    await this.loadRecent();
    await this.connectHub();
  }

  private async connectHub(): Promise<void> {
    if (this.hubConnection) {
      return;
    }

    try {
      this.hubConnection = new signalR.HubConnectionBuilder()
        .withUrl(`${this.apiBaseUrl}/hubs/notifications`, {
          withCredentials: true,
          transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling,
        })
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();

      this.hubConnection.on('NotificationReceived', (notification: NotificationItem) => {
        this.onRealTimeNotificationReceived(notification);
      });

      this.hubConnection.onreconnected(() => {
        this.isConnected.set(true);
        this.stopPollingFallback();
        this.refreshUnreadCount();
      });

      this.hubConnection.onclose(() => {
        this.isConnected.set(false);
        this.startPollingFallback();
      });

      await this.hubConnection.start();
      this.isConnected.set(true);
      this.stopPollingFallback();
    } catch {
      this.isConnected.set(false);
      this.startPollingFallback();
    }
  }

  private onRealTimeNotificationReceived(item: NotificationItem): void {
    this.unreadCount.update((count) => count + 1);
    this.recentNotifications.update((current) => [item, ...current.slice(0, 9)]);
  }

  private startPollingFallback(): void {
    if (this.pollIntervalId) return;
    this.pollIntervalId = setInterval(() => {
      if (this.auth.isAuthenticated()) {
        this.refreshUnreadCount();
      }
    }, 30000);
  }

  private stopPollingFallback(): void {
    if (this.pollIntervalId) {
      clearInterval(this.pollIntervalId);
      this.pollIntervalId = null;
    }
  }

  async refreshUnreadCount(): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.http.get<PaginatedNotifications>(
          `${this.apiBaseUrl}/notifications?unreadOnly=true&pageSize=1`
        )
      );
      this.unreadCount.set(res.totalCount);
    } catch {
      // Ignore background refresh errors
    }
  }

  async loadRecent(): Promise<void> {
    try {
      const res = await firstValueFrom(
        this.http.get<PaginatedNotifications>(
          `${this.apiBaseUrl}/notifications?page=1&pageSize=10`
        )
      );
      this.recentNotifications.set(res.items);
    } catch {
      // Ignore background load errors
    }
  }

  async getNotifications(page = 1, pageSize = 20, unreadOnly = false): Promise<PaginatedNotifications> {
    return await firstValueFrom(
      this.http.get<PaginatedNotifications>(
        `${this.apiBaseUrl}/notifications?page=${page}&pageSize=${pageSize}${unreadOnly ? '&unreadOnly=true' : ''}`
      )
    );
  }

  async markAsRead(id: string): Promise<void> {
    try {
      await firstValueFrom(
        this.http.patch<void>(`${this.apiBaseUrl}/notifications/${id}/read`, {})
      );
      this.unreadCount.update((c) => Math.max(0, c - 1));
      this.recentNotifications.update((list) =>
        list.map((item) => (item.id === id ? { ...item, isRead: true } : item))
      );
    } catch {
      // Handle error gracefully
    }
  }

  async markAllAsRead(): Promise<void> {
    try {
      await firstValueFrom(
        this.http.patch<void>(`${this.apiBaseUrl}/notifications/read-all`, {})
      );
      this.unreadCount.set(0);
      this.recentNotifications.update((list) =>
        list.map((item) => ({ ...item, isRead: true }))
      );
    } catch {
      // Handle error gracefully
    }
  }

  async getPreferences(): Promise<any[]> {
    return await firstValueFrom(
      this.http.get<any[]>(`${this.apiBaseUrl}/notifications/preferences`)
    );
  }

  async updatePreferences(preferences: any[]): Promise<void> {
    await firstValueFrom(
      this.http.put<void>(`${this.apiBaseUrl}/notifications/preferences`, { preferences })
    );
  }

  async disconnect(): Promise<void> {
    this.stopPollingFallback();
    if (this.hubConnection) {
      try {
        await this.hubConnection.stop();
      } catch {
        // Safe to ignore
      }
      this.hubConnection = null;
    }
    this.isConnected.set(false);
    this.unreadCount.set(0);
    this.recentNotifications.set([]);
  }
}
