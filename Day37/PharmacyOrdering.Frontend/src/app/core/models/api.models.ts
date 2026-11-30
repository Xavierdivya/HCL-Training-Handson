export type Role = 'Admin' | 'Pharmacist' | 'Customer';

export type PrescriptionStatus =
  | 'Pending'
  | 'UnderReview'
  | 'Approved'
  | 'Rejected'
  | 'RequiresCorrection';

export type OrderStatus =
  | 'Pending'
  | 'PrescriptionReviewPending'
  | 'Approved'
  | 'Processing'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled'
  | 'Rejected';

export type PaymentStatus = 'Pending' | 'Paid' | 'Failed' | 'Refunded';
export type PaymentMethod = 'CashOnDelivery' | 'MockCardGateway';

export interface AuthResponse {
  token: string;
  expiresAt: string;
  userId: string;
  fullName: string;
  email: string;
  role: Role;
}

export interface CurrentUser {
  userId: string;
  fullName: string;
  email: string;
  phoneNumber?: string;
  role: Role;
  isActive?: boolean;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  phoneNumber?: string;
  password: string;
  confirmPassword: string;
}

export interface Category {
  categoryId: number;
  name: string;
  slug: string;
  description: string;
  iconName: string;
  isActive: boolean;
  medicineCount: number;
}

export interface CreateCategoryRequest {
  name: string;
  description: string;
  iconName: string;
  isActive: boolean;
}

export interface Medicine {
  medicineId: number;
  name: string;
  genericName: string;
  brandName: string;
  description: string;
  categoryId: number;
  categoryName: string;
  sku: string;
  price: number;
  isPrescriptionRequired: boolean;
  requiresSpecialAuthorization: boolean;
  isFeatured: boolean;
  isPopular: boolean;
  isActive: boolean;
  imageUrl?: string | null;
  availableStock: number;
  lowStockThreshold: number;
  isInStock: boolean;
  isLowStock: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface MedicineSearchParams {
  search?: string;
  brand?: string;
  categoryId?: number | null;
  minPrice?: number | null;
  maxPrice?: number | null;
  prescriptionRequired?: boolean | null;
  featuredOnly?: boolean;
  popularOnly?: boolean;
  includeInactive?: boolean;
  sortBy?: string;
  page?: number;
  pageSize?: number;
}

export interface CreateMedicineRequest {
  name: string;
  genericName: string;
  brandName: string;
  description: string;
  categoryId: number;
  sku: string;
  price: number;
  isPrescriptionRequired: boolean;
  requiresSpecialAuthorization: boolean;
  isFeatured: boolean;
  isPopular: boolean;
  isActive: boolean;
  lowStockThreshold: number;
  imageUrl?: string | null;
}

export interface CartItem {
  cartItemId: number;
  medicineId: number;
  medicineName: string;
  brandName: string;
  genericName: string;
  imageUrl?: string | null;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  availableStock: number;
  isPrescriptionRequired: boolean;
  requiresSpecialAuthorization: boolean;
}

export interface Cart {
  cartId: number;
  items: CartItem[];
  totalItems: number;
  subtotal: number;
  total: number;
  requiresPrescription: boolean;
}

export interface DeliveryAddress {
  deliveryAddressId: number;
  recipientName: string;
  phoneNumber: string;
  addressLine1: string;
  addressLine2?: string | null;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  isDefault: boolean;
}

export interface CreateDeliveryAddressRequest {
  recipientName: string;
  phoneNumber: string;
  addressLine1: string;
  addressLine2?: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
  isDefault: boolean;
}

export interface PrescriptionOrderItemSummary {
  medicineId: number;
  medicineName: string;
  quantity: number;
  isPrescriptionRequired: boolean;
}

export interface PrescriptionOrderSummary {
  orderId: number;
  orderNumber: string;
  orderStatus: OrderStatus;
  totalAmount: number;
  items: PrescriptionOrderItemSummary[];
}

export interface Prescription {
  prescriptionId: number;
  referenceNumber: string;
  customerId: string;
  customerName: string;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  status: PrescriptionStatus;
  patientNotes?: string | null;
  pharmacistNotes?: string | null;
  rejectionReason?: string | null;
  reviewedByName?: string | null;
  reviewedAt?: string | null;
  uploadedAt: string;
  associatedOrders: PrescriptionOrderSummary[];
}

export interface ReviewPrescriptionRequest {
  status: PrescriptionStatus;
  pharmacistNotes?: string;
  rejectionReason?: string;
}

export interface OrderItem {
  orderItemId: number;
  medicineId: number;
  medicineName: string;
  brandName: string;
  quantity: number;
  unitPrice: number;
  subTotal: number;
  isPrescriptionRequired: boolean;
}

export interface PaymentInfo {
  paymentId: number;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus;
  amount: number;
  transactionReference?: string | null;
  providerName: string;
  paidAt?: string | null;
  failureReason?: string | null;
}

export interface Order {
  orderId: number;
  orderNumber: string;
  customerId: string;
  customerName: string;
  customerEmail: string;
  orderDate: string;
  totalAmount: number;
  orderStatus: OrderStatus;
  paymentStatus: PaymentStatus;
  requiresPrescription: boolean;
  prescriptionId?: number | null;
  prescriptionReference?: string | null;
  prescriptionStatus?: PrescriptionStatus | null;
  deliveryRecipient: string;
  deliveryPhone: string;
  deliveryAddressSnapshot: string;
  notes?: string | null;
  items: OrderItem[];
  payment?: PaymentInfo | null;
}

export interface CreateOrderRequest {
  deliveryAddressId?: number | null;
  newDeliveryAddress?: CreateDeliveryAddressRequest | null;
  prescriptionId?: number | null;
  paymentMethod: PaymentMethod;
  simulatePaymentFailure?: boolean;
  notes?: string;
}

export interface MedicineBatch {
  batchId: number;
  medicineId: number;
  medicineName: string;
  sku: string;
  batchNumber: string;
  expiryDate: string;
  initialQuantity: number;
  availableQuantity: number;
  receivedDate: string;
  isActive: boolean;
  isExpired: boolean;
  isNearExpiry: boolean;
}

export interface AddBatchRequest {
  medicineId: number;
  batchNumber: string;
  expiryDate: string;
  quantity: number;
}

export interface UpdateBatchStockRequest {
  availableQuantity: number;
  isActive: boolean;
  notes?: string;
}

export interface LowStockMedicine {
  medicineId: number;
  name: string;
  sku: string;
  availableStock: number;
  lowStockThreshold: number;
}

export interface InventoryAlerts {
  lowStockMedicines: LowStockMedicine[];
  expiredBatches: MedicineBatch[];
  nearExpiryBatches: MedicineBatch[];
}

export interface InventoryTransaction {
  transactionId: number;
  medicineId: number;
  medicineName: string;
  batchId: number;
  batchNumber: string;
  orderId?: number | null;
  transactionType: string;
  quantityChange: number;
  performedByName?: string | null;
  notes?: string | null;
  createdAt: string;
}

export interface UserSummary {
  userId: string;
  fullName: string;
  email: string;
  phoneNumber?: string | null;
  role: Role;
  isActive: boolean;
  createdAt: string;
}

export interface CreatePharmacistRequest {
  fullName: string;
  email: string;
  phoneNumber?: string;
  password: string;
}

export interface AdminDashboardStats {
  totalCustomers: number;
  totalPharmacists: number;
  totalMedicines: number;
  totalCategories: number;
  totalOrders: number;
  pendingOrders: number;
  completedOrders: number;
  totalPrescriptions: number;
  lowStockMedicinesCount: number;
  expiredBatchesCount: number;
  nearExpiryBatchesCount: number;
}

export interface PharmacistDashboardStats {
  totalPrescriptions: number;
  pendingPrescriptions: number;
  underReviewPrescriptions: number;
  approvedPrescriptions: number;
  rejectedPrescriptions: number;
  requiresCorrectionPrescriptions: number;
  ordersAwaitingReview: number;
}
