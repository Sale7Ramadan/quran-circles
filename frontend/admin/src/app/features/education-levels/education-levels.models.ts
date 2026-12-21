export interface EducationLevel {
  id: number;
  name: string;
  displayOrder: number;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: number;
}
export interface EducationLevelFields {
  name: string;
  displayOrder: number;
}
