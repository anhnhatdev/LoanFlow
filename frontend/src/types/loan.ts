export type DocumentType =
  | 'IdCard'
  | 'IncomeProof'
  | 'BankStatement'
  | 'CollateralDocument'
  | 'EmploymentContract'
  | 'Other';

export interface LoanDocument {
  id: string;
  loanApplicationId: string;
  documentType: DocumentType;
  fileName: string;
  filePath: string;
  contentType: string;
  fileSizeBytes: number;
  uploadedAtUtc: string;
}

export interface LoanStatusHistory {
  id: string;
  fromStatus: string;
  toStatus: string;
  action: string;
  changedByUserId?: string;
  changedByActor: string;
  changedAtUtc: string;
  note: string;
}

export interface LoanApplication {
  id: string;
  customerId: string;
  customerName: string;
  customerEmail: string;
  customerPhone?: string;
  amount: number;
  purpose: string;
  termMonths: number;
  monthlyIncome: number;
  status: string;
  reviewerId?: string;
  reviewerName?: string;
  approverId?: string;
  approverName?: string;
  reviewerNotes?: string;
  approverNotes?: string;
  rejectionReason?: string;
  additionalDocsRequestedNote?: string;
  rowVersion: string;
  createdAtUtc: string;
  submittedAtUtc?: string;
  approvedAtUtc?: string;
  rejectedAtUtc?: string;
  disbursedAtUtc?: string;
  cancelledAtUtc?: string;
  maxAllowedBorrowingCapacity?: number;
  allowedActions?: string[];
  documents?: LoanDocument[];
  statusHistories?: LoanStatusHistory[];
  hasConflictOfInterest?: boolean;
}

export interface PaginatedList<T> {
  items: T[];
  pageIndex: number;
  totalPages: number;
  totalCount: number;
  pageSize: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
