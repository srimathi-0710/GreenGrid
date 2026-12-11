import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdminDashboardDto,
  AiChatResponseDto,
  AuditLogDto,
  CreateSolarRequestDto,
  CustomerDashboardDto,
  CustomerSummaryDto,
  EngineerDashboardDto,
  EngineerSummaryDto,
  InspectionDto,
  InstallationDto,
  NotificationDto,
  PagedResult,
  PaymentDto,
  PaymentReceiptDto,
  RebateRuleDto,
  SolarApplicationFullReportDto,
  SolarQuoteDto,
  SolarRequestDto,
  SolarSavingsPredictionRequest,
  SolarSavingsPredictionResponse,
  StaffDashboardDto
} from '../models/greengrid.models';

@Injectable({ providedIn: 'root' })
export class SolarApiService {
  private readonly api = environment.apiUrl;

  constructor(private http: HttpClient) {}

  // Dashboards & Notifications
  getAdminDashboard(): Observable<AdminDashboardDto> {
    return this.http.get<AdminDashboardDto>(`${this.api}/dashboard/admin`);
  }

  getCustomerDashboard(): Observable<CustomerDashboardDto> {
    return this.http.get<CustomerDashboardDto>(`${this.api}/dashboard/customer`);
  }

  getEngineerDashboard(): Observable<EngineerDashboardDto> {
    return this.http.get<EngineerDashboardDto>(`${this.api}/dashboard/engineer`);
  }

  getStaffDashboard(): Observable<StaffDashboardDto> {
    return this.http.get<StaffDashboardDto>(`${this.api}/dashboard/staff`);
  }

  getNotifications(): Observable<NotificationDto[]> {
    return this.http.get<NotificationDto[]>(`${this.api}/dashboard/notifications`);
  }

  markNotificationRead(id: number): Observable<void> {
    return this.http.patch<void>(`${this.api}/dashboard/notifications/${id}/read`, {});
  }

  // Solar Applications
  getApplications(paramsObj?: {
    page?: number;
    pageSize?: number;
    search?: string;
    status?: string;
    minCapacityKw?: number;
    sortBy?: string;
    sortDesc?: boolean;
  }): Observable<PagedResult<SolarRequestDto>> {
    let params = new HttpParams();
    if (paramsObj) {
      Object.entries(paramsObj).forEach(([k, v]) => {
        if (v !== undefined && v !== null && v !== '') {
          params = params.set(k, String(v));
        }
      });
    }
    return this.http.get<PagedResult<SolarRequestDto>>(`${this.api}/applications`, { params });
  }

  getHighCapacityApplications(minCapacityKw = 5): Observable<SolarRequestDto[]> {
    return this.http.get<SolarRequestDto[]>(`${this.api}/applications/high-capacity`, {
      params: new HttpParams().set('minCapacityKw', minCapacityKw)
    });
  }

  getApplicationById(id: number): Observable<SolarRequestDto> {
    return this.http.get<SolarRequestDto>(`${this.api}/applications/${id}`);
  }

  createApplication(dto: CreateSolarRequestDto): Observable<SolarRequestDto> {
    return this.http.post<SolarRequestDto>(`${this.api}/applications`, dto);
  }

  uploadApplicationDocument(id: number, file: File): Observable<SolarRequestDto> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<SolarRequestDto>(`${this.api}/applications/${id}/documents`, formData);
  }

  allocateEngineer(solarRequestId: number, engineerId?: number | null, autoAllocate = false): Observable<SolarRequestDto> {
    return this.http.post<SolarRequestDto>(`${this.api}/applications/allocate-engineer`, {
      solarRequestId,
      engineerId: engineerId ?? null,
      autoAllocate
    });
  }

  approveApplication(id: number): Observable<SolarRequestDto> {
    return this.http.post<SolarRequestDto>(`${this.api}/applications/${id}/approve`, {});
  }

  rejectApplication(id: number, reason: string): Observable<SolarRequestDto> {
    return this.http.post<SolarRequestDto>(`${this.api}/applications/${id}/reject`, { reason });
  }

  predictSavings(dto: SolarSavingsPredictionRequest): Observable<SolarSavingsPredictionResponse> {
    return this.http.post<SolarSavingsPredictionResponse>(`${this.api}/applications/savings-predictor`, dto);
  }

  // Inspections
  getInspections(page = 1, pageSize = 10, search = ''): Observable<PagedResult<InspectionDto>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    return this.http.get<PagedResult<InspectionDto>>(`${this.api}/inspections`, { params });
  }

  getInspectionById(id: number): Observable<InspectionDto> {
    return this.http.get<InspectionDto>(`${this.api}/inspections/${id}`);
  }

  scheduleInspection(payload: {
    solarRequestId: number;
    engineerId: number;
    scheduledDate: string;
    scheduledTimeSlot: string;
  }): Observable<InspectionDto> {
    return this.http.post<InspectionDto>(`${this.api}/inspections/schedule`, payload);
  }

  updateInspectionStatus(id: number, status: string, notes?: string): Observable<InspectionDto> {
    return this.http.patch<InspectionDto>(`${this.api}/inspections/${id}/status`, { status, notes });
  }

  submitInspectionReport(id: number, payload: {
    roofSuitability: string;
    shadingFactorPercent: number;
    recommendedPanelType: string;
    recommendedCapacityKw: number;
    structuralNotes?: string;
    findings: string;
    photoUrls: string[];
  }): Observable<InspectionDto> {
    return this.http.post<InspectionDto>(`${this.api}/inspections/${id}/report`, payload);
  }

  uploadInspectionPhoto(id: number, file: File): Observable<InspectionDto> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<InspectionDto>(`${this.api}/inspections/${id}/photos`, formData);
  }

  // Quotations
  getQuotes(solarRequestId?: number): Observable<SolarQuoteDto[]> {
    let params = new HttpParams();
    if (solarRequestId) params = params.set('solarRequestId', solarRequestId);
    return this.http.get<SolarQuoteDto[]>(`${this.api}/quotes`, { params });
  }

  generateQuote(payload: {
    solarRequestId: number;
    inspectionId?: number | null;
    baseInstallationCost: number;
    equipmentCost: number;
    laborCost: number;
    governmentSubsidyAmount: number;
    validDays: number;
  }): Observable<SolarQuoteDto> {
    return this.http.post<SolarQuoteDto>(`${this.api}/quotes`, payload);
  }

  respondToQuote(id: number, accept: boolean): Observable<SolarQuoteDto> {
    return this.http.post<SolarQuoteDto>(`${this.api}/quotes/${id}/respond?accept=${accept}`, {});
  }

  // Payments
  getPayments(): Observable<PaymentDto[]> {
    return this.http.get<PaymentDto[]>(`${this.api}/payments`);
  }

  processPayment(payload: {
    solarQuoteId: number;
    paymentMethod: string;
    idempotencyKey: string;
    simulateFailure?: boolean;
  }): Observable<PaymentDto> {
    return this.http.post<PaymentDto>(`${this.api}/payments/process`, payload);
  }

  getPaymentReceipt(paymentId: number): Observable<PaymentReceiptDto> {
    return this.http.get<PaymentReceiptDto>(`${this.api}/payments/${paymentId}/receipt`);
  }

  downloadPaymentReceipt(paymentId: number): Observable<Blob> {
    return this.http.get(`${this.api}/payments/${paymentId}/receipt/download`, { responseType: 'blob' });
  }

  // Installations
  getInstallations(): Observable<InstallationDto[]> {
    return this.http.get<InstallationDto[]>(`${this.api}/installations`);
  }

  scheduleInstallation(payload: {
    solarRequestId: number;
    engineerId?: number | null;
    scheduledStartDate: string;
    estimatedCompletionDate: string;
    milestoneNotes?: string;
  }): Observable<InstallationDto> {
    return this.http.post<InstallationDto>(`${this.api}/installations/schedule`, payload);
  }

  updateInstallationProgress(id: number, payload: {
    status: string;
    progressPercentage: number;
    milestoneNotes?: string;
  }): Observable<InstallationDto> {
    return this.http.put<InstallationDto>(`${this.api}/installations/${id}/progress`, payload);
  }

  // Admin & Staff Management
  getCustomers(page = 1, pageSize = 10, search = ''): Observable<PagedResult<CustomerSummaryDto>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    return this.http.get<PagedResult<CustomerSummaryDto>>(`${this.api}/admin/customers`, { params });
  }

  getEngineers(): Observable<EngineerSummaryDto[]> {
    return this.http.get<EngineerSummaryDto[]>(`${this.api}/admin/engineers`);
  }

  createEngineer(payload: Record<string, unknown>): Observable<EngineerSummaryDto> {
    return this.http.post<EngineerSummaryDto>(`${this.api}/admin/engineers`, payload);
  }

  updateEngineerAvailability(engineerId: number, payload: { isAvailable: boolean; maxConcurrentInspections?: number; serviceLocation?: string }): Observable<EngineerSummaryDto> {
    return this.http.patch<EngineerSummaryDto>(`${this.api}/admin/engineers/${engineerId}/availability`, payload);
  }

  getRebateRules(): Observable<RebateRuleDto[]> {
    return this.http.get<RebateRuleDto[]>(`${this.api}/admin/rebate-rules`);
  }

  createRebateRule(payload: Record<string, unknown>): Observable<RebateRuleDto> {
    return this.http.post<RebateRuleDto>(`${this.api}/admin/rebate-rules`, payload);
  }

  toggleRebateRule(id: number, isActive: boolean): Observable<RebateRuleDto> {
    return this.http.patch<RebateRuleDto>(`${this.api}/admin/rebate-rules/${id}/toggle?isActive=${isActive}`, {});
  }

  getAuditLogs(page = 1, pageSize = 15, search = ''): Observable<PagedResult<AuditLogDto>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search) params = params.set('search', search);
    return this.http.get<PagedResult<AuditLogDto>>(`${this.api}/admin/audit-logs`, { params });
  }

  getFullAdoNetReport(status?: string, minCapacityKw?: number): Observable<SolarApplicationFullReportDto[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (minCapacityKw) params = params.set('minCapacityKw', minCapacityKw);
    return this.http.get<SolarApplicationFullReportDto[]>(`${this.api}/admin/reports/full`, { params });
  }

  runMaintenanceReminders(): Observable<{ remindersGenerated: number }> {
    return this.http.post<{ remindersGenerated: number }>(`${this.api}/admin/maintenance-reminders/run`, {});
  }

  // AI Chat Assistant
  askAiAssistant(message: string, sessionKey?: string): Observable<AiChatResponseDto> {
    return this.http.post<AiChatResponseDto>(`${this.api}/aichat/ask`, { message, sessionKey });
  }
}
