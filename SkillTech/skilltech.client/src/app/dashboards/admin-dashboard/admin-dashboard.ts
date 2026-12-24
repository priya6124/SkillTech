import { Component, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: false,
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.css',
})
export class AdminDashboard {
  readonly activeNav = signal('Overview');
  readonly isLoggingOut = signal(false);

  readonly navItems = ['Overview', 'Trainers', 'Students', 'Courses', 'Branches & Rooms', 'Bookings', 'Reports'];

  readonly stats = [
    { label: 'Total Students', value: '1,248', hint: '+86 this month', tone: 'indigo' },
    { label: 'Active Trainers', value: '42', hint: 'Across 3 training centers', tone: 'sky' },
    { label: 'Pending Approvals', value: '5', hint: 'Trainer applications awaiting review', tone: 'amber' },
    { label: 'Monthly Revenue', value: '$28.4k', hint: '+12% vs last month', tone: 'teal' },
  ];

  readonly pendingApprovals = [
    { name: 'Kavya Sharma', specialty: 'Classical Vocal', branch: 'Downtown Center', submitted: '2 hours ago', status: 'Pending', badge: 'dash-badge--amber' },
    { name: 'Liam O’Connor', specialty: 'Acoustic Guitar', branch: 'Central Branch', submitted: 'Yesterday', status: 'Pending', badge: 'dash-badge--amber' },
    { name: 'Neha Verma', specialty: 'Contemporary Dance', branch: 'Westside Studio', submitted: '2 days ago', status: 'In Review', badge: 'dash-badge--sky' },
  ];

  readonly utilization = [
    { branch: 'Downtown Center', rooms: '6 studios', percent: 84, tone: '' },
    { branch: 'Central Branch', rooms: '5 rooms', percent: 71, tone: 'progress-fill--emerald' },
    { branch: 'Westside Studio', rooms: '3 halls', percent: 58, tone: 'progress-fill--amber' },
  ];

  constructor(
    public readonly authService: AuthService,
    private readonly router: Router
  ) {}

  get roleLabel(): string {
    return this.authService.getPrimaryRoleLabel();
  }

  get userInitials(): string {
    const name = this.authService.currentUser()?.displayName?.trim() ?? '';
    if (!name) return 'AD';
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
