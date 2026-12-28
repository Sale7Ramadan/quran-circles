export interface Teacher {
  hasPhoto?: boolean;
  id: string;
  userId: string;
  userName: string;
  fullName: string;
  gender: 1 | 2;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: string | null;
  membershipId: string;
  joinedAt: string;
}

export interface TeacherPage {
  items: Teacher[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface TeacherQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  gender: 1 | 2 | null;
  sortBy: 'fullName' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}

export interface CreateTeacher {
  userName: string;
  password: string;
  fullName: string;
  gender: 1 | 2;
  phoneNumber: string | null;
}

export interface PatchTeacher {
  version: string | null;
  fullName?: string;
  userName?: string;
  phoneNumber?: string | null;
}
