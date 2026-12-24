import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { BrowserModule } from '@angular/platform-browser';
import { App } from './app';
import { AppRoutingModule } from './app-routing-module';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AdminDashboard } from './dashboards/admin-dashboard/admin-dashboard';
import { StudentDashboard } from './dashboards/student-dashboard/student-dashboard';
import { TrainerDashboard } from './dashboards/trainer-dashboard/trainer-dashboard';
import { AuthLayout } from './layouts/auth-layout/auth-layout';
import { Login } from './login/login';
import { Register } from './register/register';

@NgModule({
  declarations: [
    App,
    AuthLayout,
    Login,
    Register,
    StudentDashboard,
    TrainerDashboard,
    AdminDashboard,
  ],
  imports: [BrowserModule, ReactiveFormsModule, AppRoutingModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([authInterceptor])),
  ],
  bootstrap: [App],
})
export class AppModule {}
