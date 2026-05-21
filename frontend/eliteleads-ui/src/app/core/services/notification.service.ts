import { Injectable, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, interval, of, Subscription, switchMap, startWith } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import { NotificationDto, NotificationPage } from '../models/notification.model';

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
  private apiUrl = `${environment.apiUrl}/notifications`;
  private unreadCount$ = new BehaviorSubject<number>(0);
  private pollSub?: Subscription;

  readonly unreadCount = this.unreadCount$.asObservable();

  constructor(private http: HttpClient) {}

  startPolling(): void {
    if (this.pollSub) return;
    this.pollSub = interval(60_000).pipe(
      startWith(0),
      switchMap(() =>
        this.http.get<any>(`${this.apiUrl}/unread-count`).pipe(
          catchError(() => of(null))
        )
      )
    ).subscribe({
      next: (res) => { if (res) this.unreadCount$.next(res.data ?? 0); }
    });
  }

  stopPolling(): void {
    this.pollSub?.unsubscribe();
    this.pollSub = undefined;
  }

  getNotifications(page = 1, pageSize = 20) {
    return this.http.get<any>(`${this.apiUrl}?page=${page}&pageSize=${pageSize}`);
  }

  markAsRead(id: number) {
    return this.http.put<any>(`${this.apiUrl}/${id}/read`, {});
  }

  markAllAsRead() {
    return this.http.put<any>(`${this.apiUrl}/read-all`, {});
  }

  refreshCount(): void {
    this.http.get<any>(`${this.apiUrl}/unread-count`).subscribe({
      next: (res) => this.unreadCount$.next(res.data ?? 0)
    });
  }

  ngOnDestroy(): void { this.stopPolling(); }
}
