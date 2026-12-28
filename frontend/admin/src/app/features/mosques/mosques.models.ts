export interface MosqueSummary {
  id: string;
  name: string;
  address: string | null;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
  version: number;
}

export interface MosqueDetails extends MosqueSummary {
  hasLogo?: boolean;
  description: string | null;
  updatedAt: string | null;
}

export interface MosqueListResponse {
  items: MosqueSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface MosqueListQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  sortBy: 'name' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}

export const defaultMosqueQuery: Readonly<MosqueListQuery> = {
  page: 1,
  pageSize: 30,
  search: '',
  isActive: null,
  sortBy: 'createdAt',
  sortDirection: 'desc',
};

export interface MosqueFields {
  name: string;
  description: string | null;
  address: string | null;
  phoneNumber: string | null;
}
