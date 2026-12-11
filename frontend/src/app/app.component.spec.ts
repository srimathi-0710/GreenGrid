import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { AppComponent } from './app.component';
import { CustomerDashboardComponent } from './features/customer/customer-dashboard.component';
import { routes } from './app.routes';
import { environment } from '../environments/environment';
import { authInterceptor } from './core/interceptors/auth.interceptor';

describe('GreenGrid Frontend', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('should create AppComponent', async () => {
    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(AppComponent);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should activate /customer/dashboard via router and render CustomerDashboardComponent', async () => {
    localStorage.setItem('greengrid_auth_session', JSON.stringify({
      token: 'test-jwt',
      expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      userId: 10,
      fullName: 'Sridhar S',
      email: 'sridhar@test.com',
      role: 'Customer',
      customerId: 5
    }));

    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    }).compileComponents();

    const router = TestBed.inject(Router);
    const httpMock = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();

    await router.navigateByUrl('/customer/dashboard');
    fixture.detectChanges();
    await fixture.whenStable();

    httpMock.expectOne(`${environment.apiUrl}/dashboard/notifications`).flush([]);
    httpMock.expectOne(`${environment.apiUrl}/dashboard/customer`).flush({
      totalApplications: 0,
      activeApplications: 0,
      pendingQuotes: 0,
      totalPaidAmount: 0,
      totalRebateSavings: 0,
      recentApplications: [],
      unreadNotifications: []
    });
    httpMock.expectOne(`${environment.apiUrl}/applications/savings-predictor`).flush({
      capacityKw: 6,
      estimatedMonthlyGenerationKwh: 750,
      estimatedAnnualGenerationKwh: 9000,
      estimatedMonthlySavings: 120,
      estimatedAnnualSavings: 1440,
      estimatedGrossCost: 9900,
      estimatedGreenRebate: 1782,
      estimatedNetCost: 8118,
      estimatedPaybackYears: 5.64,
      annualCo2OffsetKg: 6381
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(router.url).toBe('/customer/dashboard');
    expect(el.querySelector('h1')?.textContent).toContain('Customer Solar Dashboard');
    expect(el.querySelector('app-sidebar')?.textContent).toContain('Dashboard');
    httpMock.verify();
  });

  it('should render CustomerDashboardComponent with KPIs and Savings Predictor', async () => {
    await TestBed.configureTestingModule({
      imports: [CustomerDashboardComponent],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(CustomerDashboardComponent);
    const httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const dashReq = httpMock.expectOne(`${environment.apiUrl}/dashboard/customer`);
    dashReq.flush({
      totalApplications: 0,
      activeApplications: 0,
      pendingQuotes: 0,
      totalPaidAmount: 0,
      totalRebateSavings: 0,
      recentApplications: [],
      unreadNotifications: []
    });

    const predReq = httpMock.expectOne(`${environment.apiUrl}/applications/savings-predictor`);
    predReq.flush({
      capacityKw: 6,
      estimatedMonthlyGenerationKwh: 750,
      estimatedAnnualGenerationKwh: 9000,
      estimatedMonthlySavings: 120,
      estimatedAnnualSavings: 1440,
      estimatedGrossCost: 9900,
      estimatedGreenRebate: 1782,
      estimatedNetCost: 8118,
      estimatedPaybackYears: 5.64,
      annualCo2OffsetKg: 6381
    });

    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('h1')?.textContent).toContain('Customer Solar Dashboard');
    expect(el.textContent).toContain('Solar Savings Predictor');
    expect(el.textContent).toContain('No solar applications yet');
    httpMock.verify();
  });
});
