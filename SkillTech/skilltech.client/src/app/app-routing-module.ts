import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guestGuard, roleGuard } from './core/auth/auth.guard';
import { AdminDashboard } from './dashboards/admin-dashboard/admin-dashboard';
import { StudentDashboard } from './dashboards/student-dashboard/student-dashboard';
import { TrainerDashboard } from './dashboards/trainer-dashboard/trainer-dashboard';
import { Login } from './login/login';
import { Register } from './register/register';

const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: Login, canActivate: [guestGuard], title: 'SkillTech — Sign In' },
  { path: 'register', component: Register, canActivate: [guestGuard], title: 'SkillTech — Create Account' },
  {
    path: 'dashboard/student',
    component: StudentDashboard,
    canActivate: [roleGuard(['Student'])],
    title: 'SkillTech — Student Dashboard',
  },
  {
    path: 'dashboard/trainer',
    component: TrainerDashboard,
    canActivate: [roleGuard(['Trainer'])],
    title: 'SkillTech — Trainer Dashboard',
  },
  {
    path: 'dashboard/admin',
    component: AdminDashboard,
    canActivate: [roleGuard(['Admin', 'Support'])],
    title: 'SkillTech — Admin Dashboard',
  },
  { path: '**', redirectTo: 'login' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
