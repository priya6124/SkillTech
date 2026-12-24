import { Component, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-student-dashboard',
  standalone: false,
  templateUrl: './student-dashboard.html',
  styleUrl: './student-dashboard.css',
})
export class StudentDashboard {
  readonly activeNav = signal('Overview');
  readonly isLoggingOut = signal(false);

  readonly navItems = ['Overview', 'My Courses', 'Schedule', 'Bookings', 'Progress', 'Messages'];

  readonly stats = [
    { label: 'Enrolled Courses', value: '3', hint: '2 in progress, 1 starting soon', tone: 'indigo' },
    { label: 'Upcoming Sessions', value: '5', hint: 'Next class: Tomorrow, 10:00 AM', tone: 'sky' },
    { label: 'Attendance Rate', value: '94%', hint: '17 of 18 sessions attended', tone: 'teal' },
    { label: 'Certificates', value: '1', hint: 'Issued for completed track', tone: 'amber' },
  ];

  readonly courses = [
    { title: 'Piano Fundamentals — Level 1', trainer: 'Meera Nair', nextClass: 'Tue, 10:00 AM', progress: 72, tone: '' },
    { title: 'Contemporary Dance Cohort', trainer: 'Daniel Carter', nextClass: 'Wed, 5:30 PM', progress: 48, tone: 'progress-fill--emerald' },
    { title: 'Acoustic Guitar Essentials', trainer: 'Rohan Kulkarni', nextClass: 'Fri, 4:00 PM', progress: 25, tone: 'progress-fill--amber' },
  ];

  readonly upcomingSessions = [
    { title: 'Chord Progressions Lab', time: 'Tomorrow · 10:00 AM – 11:00 AM', room: 'Downtown · Studio A', status: 'Confirmed', badge: 'dash-badge--green' },
    { title: 'Floorwork & Rhythm Practice', time: 'Wed · 5:30 PM – 7:00 PM', room: 'Central · Hall 2', status: 'Confirmed', badge: 'dash-badge--green' },
    { title: 'Strumming Patterns Workshop', time: 'Fri · 4:00 PM – 5:00 PM', room: 'Online Live Room', status: 'Scheduled', badge: 'dash-badge--indigo' },
  ];

  constructor(
    public readonly authService: AuthService,
    private readonly router: Router
  ) {}

  get userInitials(): string {
    const name = this.authService.currentUser()?.displayName?.trim() ?? '';
    if (!name) return 'ST';
    return name.split(/\s+/).slice(0, 2).map((p) => p[0]?.toUpperCase() ?? '').join('');
  }

  selectNav(item: string): void {
    this.activeNav.set(item);
  }

  signOut(): void {
    this.isLoggingOut.set(true);
    this.authService
      .logout()
      .pipe(finalize(() => this.isLoggingOut.set(false)))
      .subscribe(() => this.router.navigate(['/login']));
  }
}
