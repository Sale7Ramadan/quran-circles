export interface Student {
  id: string;
  userId: string;
  userName: string;
  fullName: string;
  fatherName: string;
  motherName: string;
  gender: 1 | 2;
  birthYear: number;
  country: string | null;
  governorate: string | null;
  educationLevelId: number;
  educationLevelName: string;
  isEducationLevelActive: boolean;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: string | null;
  membershipId: string;
  mosqueId: string;
  status: 1 | 2;
  joinedAt: string;
  endedAt: string | null;
}
export interface StudentPage {
  items: Student[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}
export interface StudentQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  status: 1 | 2 | null;
  gender: 1 | 2 | null;
  educationLevelId: number | null;
  unenrolledOnly?: boolean;
  country: string;
  sortBy: 'fullName' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}
export interface StudentFields {
  userName: string;
  fullName: string;
  fatherName: string;
  motherName: string;
  birthYear: number;
  country: string | null;
  governorate: string | null;
  educationLevelId: number;
  phoneNumber: string | null;
}
export interface CreateStudent extends StudentFields {
  circleId?: string;
  gender: 1 | 2;
  password: string;
}
export type PatchStudent = Partial<StudentFields> & { version: string | null };
