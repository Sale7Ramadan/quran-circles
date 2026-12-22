export interface Guardian {
  id: string;
  userId: string;
  userName: string;
  fullName: string;
  phoneNumber: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: string | null;
}
export interface GuardianLink {
  id: string;
  studentId: string;
  linkedAt: string;
  guardian: Guardian;
}
export interface GuardianChild {
  id: string;
  linkId: string;
  linkedAt: string;
  fullName: string;
  gender: 1 | 2;
  birthYear: number;
  country: string | null;
  educationLevelName: string;
  mosqueId: string;
  mosqueName: string;
  membershipId: string;
  status: 1 | 2;
  circleId: string | null;
  circleName: string | null;
  isCircleActive: boolean | null;
}
export interface GuardianFields {
  fullName: string;
  userName: string;
  phoneNumber: string;
}
export interface CreateGuardian extends GuardianFields {
  password: string;
  studentId: string;
  relationshipConfirmed: boolean;
}
export interface GuardianQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  sortBy: 'fullName' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}
