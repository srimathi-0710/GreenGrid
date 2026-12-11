import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },

  // Auth
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent)
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register.component').then(m => m.RegisterComponent)
  },
  {
    path: 'forgot-password',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/forgot-password.component').then(m => m.ForgotPasswordComponent)
  },

  // Customer
  {
    path: 'customer/dashboard',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/customer-dashboard.component').then(m => m.CustomerDashboardComponent)
  },
  {
    path: 'customer/apply',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/solar-application.component').then(m => m.SolarApplicationComponent)
  },
  {
    path: 'customer/applications',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/my-applications.component').then(m => m.MyApplicationsComponent)
  },
  {
    path: 'customer/inspections',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/inspection-tracking.component').then(m => m.InspectionTrackingComponent)
  },
  {
    path: 'customer/quotations',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/quotation.component').then(m => m.QuotationComponent)
  },
  {
    path: 'customer/pay',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/payment.component').then(m => m.PaymentComponent)
  },
  {
    path: 'customer/payments',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/payment-history.component').then(m => m.PaymentHistoryComponent)
  },
  {
    path: 'customer/installations',
    canActivate: [roleGuard(['Customer'])],
    loadComponent: () => import('./features/customer/installation-tracking.component').then(m => m.InstallationTrackingComponent)
  },
  {
    path: 'customer/profile',
    canActivate: [authGuard],
    loadComponent: () => import('./features/customer/customer-profile.component').then(m => m.CustomerProfileComponent)
  },

  // Engineer
  {
    path: 'engineer/dashboard',
    canActivate: [roleGuard(['Engineer', 'Admin'])],
    loadComponent: () => import('./features/engineer/engineer-dashboard.component').then(m => m.EngineerDashboardComponent)
  },
  {
    path: 'engineer/inspections',
    canActivate: [roleGuard(['Engineer', 'Admin'])],
    loadComponent: () => import('./features/engineer/assigned-inspections.component').then(m => m.AssignedInspectionsComponent)
  },
  {
    path: 'engineer/inspections/:id',
    canActivate: [roleGuard(['Engineer', 'Admin'])],
    loadComponent: () => import('./features/engineer/inspection-details.component').then(m => m.InspectionDetailsComponent)
  },
  {
    path: 'engineer/inspections/:id/report',
    canActivate: [roleGuard(['Engineer', 'Admin'])],
    loadComponent: () => import('./features/engineer/inspection-report.component').then(m => m.InspectionReportComponent)
  },
  {
    path: 'engineer/installations',
    canActivate: [roleGuard(['Engineer', 'Admin'])],
    loadComponent: () => import('./features/engineer/installation-update.component').then(m => m.InstallationUpdateComponent)
  },

  // Office Staff
  {
    path: 'staff/dashboard',
    canActivate: [roleGuard(['OfficeStaff', 'Admin'])],
    loadComponent: () => import('./features/staff/staff-dashboard.component').then(m => m.StaffDashboardComponent)
  },
  {
    path: 'staff/review',
    canActivate: [roleGuard(['OfficeStaff', 'Admin'])],
    loadComponent: () => import('./features/staff/application-review.component').then(m => m.ApplicationReviewComponent)
  },
  {
    path: 'staff/schedules',
    canActivate: [roleGuard(['OfficeStaff', 'Admin'])],
    loadComponent: () => import('./features/staff/schedule-management.component').then(m => m.ScheduleManagementComponent)
  },

  // Admin
  {
    path: 'admin/dashboard',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/admin-dashboard.component').then(m => m.AdminDashboardComponent)
  },
  {
    path: 'admin/customers',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/customer-management.component').then(m => m.CustomerManagementComponent)
  },
  {
    path: 'admin/engineers',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/engineer-management.component').then(m => m.EngineerManagementComponent)
  },
  {
    path: 'admin/applications',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/application-management.component').then(m => m.ApplicationManagementComponent)
  },
  {
    path: 'admin/allocate',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/engineer-allocation.component').then(m => m.EngineerAllocationComponent)
  },
  {
    path: 'admin/inspections',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/inspection-management.component').then(m => m.InspectionManagementComponent)
  },
  {
    path: 'admin/rebates',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/rebate-management.component').then(m => m.RebateManagementComponent)
  },
  {
    path: 'admin/payments',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/payment-management.component').then(m => m.PaymentManagementComponent)
  },
  {
    path: 'admin/installations',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/installation-management.component').then(m => m.InstallationManagementComponent)
  },
  {
    path: 'admin/reports',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () => import('./features/admin/reports.component').then(m => m.ReportsComponent)
  },

  { path: '**', redirectTo: 'login' }
];
