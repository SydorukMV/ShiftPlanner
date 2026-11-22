export type ShiftStatus = 'Draft' | 'Published' | 'Cancelled';

export interface Shift {
  id: number;
  workZoneId: number;
  workZoneName: string;
  shiftTypeId: number;
  shiftTypeName: string;
  startsAt: string;
  endsAt: string;
  requiredEmployees: number;
  assignedEmployees: number;
  status: ShiftStatus;
}

export interface AssignedEmployee {
  employeeId: number;
  personnelNumber: string;
  fullName: string;
  assignedAt: string;
}

export interface ShiftDetails {
  id: number;
  workZoneId: number;
  workZoneName: string;
  shiftTypeId: number;
  shiftTypeName: string;
  startsAt: string;
  endsAt: string;
  requiredEmployees: number;
  status: ShiftStatus;
  assignments: AssignedEmployee[];
  version: string;
}

export interface ShiftInput {
  workZoneId: number;
  shiftTypeId: number;
  startsAt: string;
  requiredEmployees: number;
  status: ShiftStatus;
}

export interface ShiftQuery {
  zoneId: number | null;
  status: ShiftStatus | null;
  from: string | null;
  onlyUnderstaffed: boolean;
  page: number;
  pageSize: number;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface WorkZone {
  id: number;
  name: string;
  description: string | null;
}

export interface ShiftType {
  id: number;
  name: string;
  startTime: string;
  durationHours: number;
}

export const SHIFT_STATUSES: ShiftStatus[] = ['Draft', 'Published', 'Cancelled'];
