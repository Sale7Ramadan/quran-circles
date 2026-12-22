export interface Circle {
  id: string;
  mosqueId: string;
  name: string;
  description: string | null;
  gender: 1 | 2;
  levelId: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: number;
}
export interface CircleFields {
  name: string;
  description: string | null;
  gender: 1 | 2;
  levelId: string | null;
}
export interface CircleQuery {
  page: number;
  pageSize: number;
  search: string;
  isActive: boolean | null;
  gender: 1 | 2 | null;
  levelId: string | null;
  teacherId: string | null;
  sortBy: 'name' | 'createdAt';
  sortDirection: 'asc' | 'desc';
}
export interface CircleTeacher {
  id: string;
  teacherId: string;
  teacherMosqueId: string;
  fullName: string;
  isAccountActive: boolean;
  assignedAt: string;
  endedAt: string | null;
}
export interface CircleTeacherResponse {
  version: number;
  teacher: CircleTeacher | null;
}
export interface CircleSchedule {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
}
export interface CircleSchedulesResponse {
  version: number;
  items: CircleSchedule[];
}
