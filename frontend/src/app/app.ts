import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.html',
  styleUrls: ['./app.css']
})
export class App {
  clientId = 'demo';
  clientSecret = 'demo';
  token = '';

  reservationId = 'R-ui-1';
  guest = 'ana@example.com';
  bookingResponse: any = null;

  statusReservationId = 'R-ui-1';
  statusResponse: any = null;

  lookupCode = '';
  lookupResponse: any = null;

  inboxResponse: any = null;

  error = '';

  constructor(private http: HttpClient, private cdr: ChangeDetectorRef) {}

  getToken() {
    this.error = '';
    this.http.post<any>('/auth/token', {
      clientId: this.clientId,
      clientSecret: this.clientSecret
    }).subscribe({
      next: res => { this.token = res.token; this.cdr.detectChanges(); },
      error: err => { this.error = JSON.stringify(err.error); this.cdr.detectChanges(); }
    });
  }

  createBooking() {
    this.error = '';
    this.http.post<any>('/bookings', {
      reservationId: this.reservationId,
      guest: this.guest
    }, {
      headers: { Authorization: `Bearer ${this.token}` }
    }).subscribe({
      next: res => { this.bookingResponse = res; this.cdr.detectChanges(); },
      error: err => { this.error = JSON.stringify(err.error); this.cdr.detectChanges(); }
    });
  }

  checkStatus() {
    this.error = '';
    this.http.get<any>(`/bookings/${this.statusReservationId}/status`, {
      headers: { Authorization: `Bearer ${this.token}` }
    }).subscribe({
      next: res => { this.statusResponse = res; this.cdr.detectChanges(); },
      error: err => { this.error = JSON.stringify(err.error); this.cdr.detectChanges(); }
    });
  }

  lookupByCode() {
    this.error = '';
    this.http.get<any>(`/api/${this.lookupCode}`, {
      headers: { Authorization: `Bearer ${this.token}` }
    }).subscribe({
      next: res => { this.lookupResponse = res; this.cdr.detectChanges(); },
      error: err => { this.error = JSON.stringify(err.error); this.cdr.detectChanges(); }
    });
  }

  getInbox() {
    this.error = '';
    this.http.get<any>('/guest/inbox').subscribe({
      next: res => { this.inboxResponse = res; this.cdr.detectChanges(); },
      error: err => { this.error = JSON.stringify(err.error); this.cdr.detectChanges(); }
    });
  }

  useCode(code: string) {
    this.lookupCode = code;
  }
}