export interface Enrollment {
  id: string;
  studentId: string;
  membershipId: string;
  mosqueId: string;
  mosqueName: string;
  circleId: string;
  circleName: string;
  isCircleActive: boolean;
  isMosqueActive: boolean;
  enrolledAt: string;
  endedAt: string | null;
}
export interface RosterStudent {
  studentId: string;
  membershipId: string;
  enrollmentId: string;
  fullName: string;
  gender: 1 | 2;
  birthYear: number;
  educationLevelName: string;
  isAccountActive: boolean;
  enrolledAt: string;
}
export interface TeacherCircle {
  assignmentId: string;
  membershipId: string;
  circleId: string;
  circleName: string;
  gender: 1 | 2;
  levelId: string | null;
  isCircleActive: boolean;
  mosqueId: string;
  mosqueName: string;
  isMosqueActive: boolean;
  assignedAt: string;
  endedAt: string | null;
}
