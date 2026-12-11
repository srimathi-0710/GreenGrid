export type UserRole = 'Admin' | 'OfficeStaff' | 'Engineer' | 'Customer';

export type RoofDirection = 'North' | 'South' | 'East' | 'West' | 'SouthEast' | 'SouthWest' | 'Flat';

export type ApplicationStatus =
  | 'Draft'
  | 'Submitted'
  | 'UnderReview'
  | 'EngineerAllocated'
  | 'InspectionScheduled'
  | 'InspectionCompleted'
  | 'Approved'
  | 'QuotationGenerated'
  | 'QuotationAccepted'
  | 'PaymentPending'
  | 'Paid'
  | 'InstallationScheduled'
  | 'InstallationInProgress'
  | 'Completed'
  | 'Rejected'
  | 'Cancelled';

export type InspectionStatus = 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled' | 'Rescheduled';
export type QuoteStatus = 'Draft' | 'PendingCustomerApproval' | 'Approved' | 'Rejected' | 'Expired' | 'Paid';
export type PaymentStatus = 'Pending' | 'Processing' | 'Succeeded' | 'Failed' | 'Refunded';
export type InstallationStatus =
  | 'Scheduled'
  | 'SitePreparation'
  | 'MountingInProgress'
  | 'WiringAndInverter'
  | 'GridInspection'
  | 'Completed'
  | 'OnHold';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  userId: number;
  fullName: string;
  email: string;
  role: UserRole;
  customerId?: number | null;
  engineerId?: number | null;
}

export interface UserProfileDto {
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: UserRole;
  customerId?: number;
  address?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  propertyType?: string;
  utilityProvider?: string;
  engineerId?: number;
  employeeCode?: string;
  licenseNumber?: string;
  specialization?: string;
  serviceLocation?: string;
  isAvailable?: boolean;
}

export interface SolarRequestDto {
  id: number;
  applicationNumber: string;
  customerId: number;
  customerName: string;
  customerEmail: string;
  assignedEngineerId?: number | null;
  assignedEngineerName?: string | null;
  assignedEngineerCode?: string | null;
  roofAreaSqFt: number;
  capacityKw: number;
  location: string;
  city: string;
  roofDirection: RoofDirection;
  roofType: string;
  monthlyElectricityBill: number;
  monthlyConsumptionKwh: number;
  status: ApplicationStatus;
  notes?: string | null;
  supportingDocuments: string[];
  rejectionReason?: string | null;
  isGreenRebateEligible: boolean;
  estimatedGreenRebatePercentage: number;
  submittedAt: string;
  approvedAt?: string | null;
  createdAt: string;
}

export interface CreateSolarRequestDto {
  roofAreaSqFt: number;
  capacityKw: number;
  location: string;
  city: string;
  roofDirection: RoofDirection;
  roofType: string;
  monthlyElectricityBill: number;
  monthlyConsumptionKwh: number;
  notes?: string;
  submitImmediately: boolean;
}

export interface SolarSavingsPredictionRequest {
  capacityKw: number;
  monthlyConsumptionKwh: number;
  tariffPerKwh: number;
  roofDirection: RoofDirection;
}

export interface SolarSavingsPredictionResponse {
  capacityKw: number;
  estimatedMonthlyGenerationKwh: number;
  estimatedAnnualGenerationKwh: number;
  estimatedMonthlySavings: number;
  estimatedAnnualSavings: number;
  estimatedGrossCost: number;
  estimatedGreenRebate: number;
  estimatedNetCost: number;
  estimatedPaybackYears: number;
  annualCo2OffsetKg: number;
}

export interface InspectionDto {
  id: number;
  solarRequestId: number;
  applicationNumber: string;
  engineerId: number;
  engineerName: string;
  customerName: string;
  location: string;
  city: string;
  requestedCapacityKw: number;
  roofAreaSqFt: number;
  roofDirection: RoofDirection;
  scheduledDate: string;
  scheduledTimeSlot: string;
  status: InspectionStatus;
  roofSuitability: string;
  shadingFactorPercent: number;
  recommendedPanelType?: string | null;
  recommendedCapacityKw?: number | null;
  structuralNotes?: string | null;
  findings?: string | null;
  photoUrls: string[];
  completedAt?: string | null;
  createdAt: string;
}

export interface SolarQuoteDto {
  id: number;
  quoteNumber: string;
  solarRequestId: number;
  applicationNumber: string;
  customerName: string;
  capacityKw: number;
  roofDirection: RoofDirection;
  inspectionId?: number | null;
  rebateRuleId?: number | null;
  baseInstallationCost: number;
  equipmentCost: number;
  laborCost: number;
  grossTotal: number;
  governmentSubsidyAmount: number;
  greenRebatePercentage: number;
  greenRebateAmount: number;
  finalPayableAmount: number;
  estimatedAnnualSavings: number;
  paybackPeriodYears: number;
  aiExplanation?: string | null;
  status: QuoteStatus;
  validUntil: string;
  customerApprovedAt?: string | null;
  createdAt: string;
}

export interface PaymentDto {
  id: number;
  paymentReference: string;
  solarQuoteId: number;
  quoteNumber: string;
  applicationNumber: string;
  customerId: number;
  customerName: string;
  amount: number;
  currency: string;
  paymentMethod: string;
  status: PaymentStatus;
  gatewayTransactionId?: string | null;
  receiptNumber?: string | null;
  failureReason?: string | null;
  paidAt?: string | null;
  createdAt: string;
}

export interface PaymentReceiptDto {
  receiptNumber: string;
  paymentReference: string;
  gatewayTransactionId: string;
  applicationNumber: string;
  quoteNumber: string;
  customerName: string;
  customerEmail: string;
  location: string;
  capacityKw: number;
  grossTotal: number;
  governmentSubsidyAmount: number;
  greenRebateAmount: number;
  paidAmount: number;
  currency: string;
  paymentMethod: string;
  paidAtUtc: string;
}

export interface InstallationDto {
  id: number;
  solarRequestId: number;
  applicationNumber: string;
  customerName: string;
  location: string;
  capacityKw: number;
  engineerId?: number | null;
  engineerName?: string | null;
  paymentId: number;
  scheduledStartDate: string;
  estimatedCompletionDate: string;
  actualCompletionDate?: string | null;
  status: InstallationStatus;
  progressPercentage: number;
  milestoneNotes?: string | null;
  qrVerificationCode: string;
  qrCodeSvg?: string | null;
  maintenanceReminderDate?: string | null;
  createdAt: string;
}

export interface RebateRuleDto {
  id: number;
  ruleCode: string;
  name: string;
  description: string;
  minCapacityKw: number;
  maxCapacityKw: number;
  requiredRoofDirection?: RoofDirection | null;
  rebatePercentage: number;
  fixedSubsidyAmount: number;
  isActive: boolean;
  effectiveFrom: string;
}

export interface CustomerSummaryDto {
  id: number;
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  address: string;
  city: string;
  state: string;
  postalCode: string;
  propertyType: string;
  totalApplications: number;
  isActive: boolean;
  createdAt: string;
}

export interface EngineerSummaryDto {
  id: number;
  userId: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  employeeCode: string;
  licenseNumber: string;
  specialization: string;
  serviceLocation: string;
  isAvailable: boolean;
  maxConcurrentInspections: number;
  activeInspectionsCount: number;
  yearsOfExperience: number;
}

export interface NotificationDto {
  id: number;
  title: string;
  message: string;
  type: string;
  isRead: boolean;
  relatedEntityType?: string | null;
  relatedEntityId?: number | null;
  createdAt: string;
}

export interface AdminDashboardDto {
  totalCustomers: number;
  totalEngineers: number;
  totalApplications: number;
  pendingApplications: number;
  scheduledInspections: number;
  activeInstallations: number;
  completedInstallations: number;
  totalPaymentsCollected: number;
  totalGreenRebateGranted: number;
  totalInstalledCapacityKw: number;
  applicationsByStatus: { status: string; count: number }[];
  highCapacityRequests: SolarRequestDto[];
}

export interface CustomerDashboardDto {
  totalApplications: number;
  activeApplications: number;
  pendingQuotes: number;
  totalPaidAmount: number;
  totalRebateSavings: number;
  recentApplications: SolarRequestDto[];
  unreadNotifications: NotificationDto[];
}

export interface EngineerDashboardDto {
  assignedInspectionsCount: number;
  completedInspectionsCount: number;
  activeInstallationsCount: number;
  upcomingInspections: InspectionDto[];
  assignedInstallations: InstallationDto[];
}

export interface StaffDashboardDto {
  unassignedApplicationsCount: number;
  pendingQuotationsCount: number;
  scheduledInspectionsCount: number;
  pendingInstallationsCount: number;
  unassignedApplications: SolarRequestDto[];
}

export interface SolarApplicationFullReportDto {
  solarRequestId: number;
  applicationNumber: string;
  customerName: string;
  customerEmail: string;
  city: string;
  capacityKw: number;
  roofDirection: string;
  applicationStatus: string;
  engineerName?: string | null;
  engineerCode?: string | null;
  inspectionDate?: string | null;
  inspectionStatus?: string | null;
  recommendedPanelType?: string | null;
  quoteNumber?: string | null;
  grossTotal?: number | null;
  greenRebateAmount?: number | null;
  finalPayableAmount?: number | null;
  sqlComputedGreenRebate?: number | null;
}

export interface AuditLogDto {
  id: number;
  userEmail: string;
  action: string;
  entityName: string;
  entityId: string;
  details: string;
  timestamp: string;
}

export interface AiSourceCitationDto {
  documentTitle: string;
  category: string;
  sourceName: string;
  similarityScore: number;
  excerpt: string;
}

export interface AiChatResponseDto {
  sessionKey: string;
  answer: string;
  usedFallbackProvider: boolean;
  sources: AiSourceCitationDto[];
  timestampUtc: string;
}
