export type AccountRole = 'SuperAdmin' | 'MosqueAdmin' | 'Teacher' | 'Guardian' | 'Student';

export interface AuthUser {
  userId: string;
  userName: string;
  role: AccountRole;
  sessionId: string;
  scope: 'global' | 'self';
}

export interface TokenResponse {
  accessToken: string;
  expiresAt: string;
}

export interface AccessSession {
  token: string;
  expiresAt: number;
  epoch: string;
  user: AuthUser;
}

export function isAdministrator(user: AuthUser | null): boolean {
  return user?.role === 'SuperAdmin' || user?.role === 'MosqueAdmin';
}

export const roleLabels: Record<AccountRole, string> = {
  SuperAdmin: 'مدير النظام',
  MosqueAdmin: 'مدير الجامع',
  Teacher: 'معلم',
  Guardian: 'ولي أمر',
  Student: 'طالب',
};

export class AuthFlowError extends Error {}

export class AuthContextChangedError extends AuthFlowError {
  constructor() {
    super('تغيّرت جلسة الدخول. أعد فتح الصفحة المطلوبة.');
  }
}

export class AuthRetryRequiredError extends AuthFlowError {
  constructor() {
    super('تم تجديد الجلسة. راجع البيانات ثم أعد تنفيذ العملية.');
  }
}
