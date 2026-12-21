export interface CircleLevel {
  id: string;
  mosqueId: string;
  name: string;
  description: string | null;
  displayOrder: number;
  isActive: boolean;
  createdAt: string;
  updatedAt: string | null;
  version: number;
}
export interface CircleLevelFields {
  name: string;
  description: string | null;
  displayOrder: number;
}
