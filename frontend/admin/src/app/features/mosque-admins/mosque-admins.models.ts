export interface MosqueAdmin {
  id: string;
  userName: string;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: string | null;
}
export interface MosqueAdminPage {
  items: MosqueAdmin[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}
export interface AdminAssignment {
  id: string;
  userId: string;
  userName: string;
  isAccountActive: boolean;
  assignedAt: string;
}
export interface AdminAssignmentPage {
  items: AdminAssignment[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}
export interface AdminQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  sortBy: 'userName' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}
export interface CreateAdmin {
  userName: string;
  password: string;
  phoneNumber: string | null;
}
