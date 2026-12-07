export type Role = 'Dispatcher' | 'Technician';

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: { id: string; username: string; name: string; role: Role };
}

export interface EventSummary {
  id: string;
  title: string;
  source: string;
  location: string;
  priority: string;
  status: string;
  assignedTechnicianId: string | null;
  assignedTechnicianName: string | null;
  createdAt: string;
}

export interface EventDetail extends EventSummary {
  description: string;
  externalId: string;
  rowVersion: string;
  statusHistory: { previousStatus: string; newStatus: string; timestamp: string; changedByName: string | null }[];
  reassignmentHistory: {
    previousTechnicianName: string | null;
    newTechnicianName: string | null;
    timestamp: string;
    changedByName: string | null;
  }[];
}

export interface EventAssigned {
  id: string;
  title: string;
}

export interface EventCreated {
  id: string;
  title: string;
  source: string;
  priority: string;
  receivedAt: string;
}

export interface Technician {
  id: string;
  displayName: string;
}
