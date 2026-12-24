import { Component, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-trainer-dashboard',
  standalone: false,
  templateUrl: './trainer-dashboard.html',
  styleUrl: './trainer-dashboard.css',
})
export class TrainerDashboard {
  readonly activeNav = signal('Overview');
  readonly isLoggingOut = signal(false);

  readonly navItems = ['Overview', 'My Sessions', 'Students', 'Availability', 'Attendance', 'Messages'];

  readonly stats = [
    { label: 'Active Students', value: '28', hint: 'Across 4 active cohorts', tone: 'indigo' },
    { label: "Today's Sessions", value: '3', hint: 'Next starts at 11:30 AM', tone: 'sky' },
    { label: 'Hours Taught', value: '42h', hint: 'This month', tone: 'teal' },
    { label: 'Learner Rating', value: '4.9', hint: 'Based on 64 reviews', tone: 'amber' },
  ];

  readonly schedule = [
    { course: 'Piano Fundamentals — Batch A', time: '11:30 AM – 12:30 PM', room: 'Downtown · Studio A', learners: '8 learners', status: 'Upcoming', badge: 'dash-badge--sky' },
    { course: 'Keyboard Improvisation (1:1)', time: '2:00 PM – 3:00 PM', room: 'Online Live Room', learners: '1 learner', status: 'Confirmed', badge: 'dash-badge--green' },
    { course: 'Music Theory Foundations', time: '5:00 PM – 6:30 PM', room: 'Central · Room 4', learners: '12 learners', status: 'Scheduled', badge: 'dash-badge--indigo' },
  ];

  readonly learners = [
    { name: 'Priya Menon', track: 'Piano Fundamentals', attendance: '96%', status: 'On Track', badge: 'dash-badge--green' },
    { name: 'Arjun Rao', track: 'Music Theory', attendance: '88%', status: 'Active', badge: 'dash-badge--indigo' },
    { name: 'Hannah Brooks', track: 'Keyboard 1:1', attendance: '100%', status: 'Excelling', badge: 'dash-badge--sky' },
  ];

  constructor(
    public readonly authService: AuthService,
    private readonly router: Router
  ) {}

  get userInitials(): string {
    const name = this.authService.currentUser()?.displayName?.trim() ?? '';
    if (!name) return 'TR';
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
