export type ConnectionStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

export interface PermissionsChangedMessage {
  reason: string;
  occurredAt: string;
}
export interface ForceLogoutMessage {
  reason: 'disabled' | 'deleted' | 'password-reset';
  occurredAt: string;
}
export interface EntityChangedMessage {
  entity: string;
  action: string;
  id: string | null;
  occurredAt: string;
}

export interface ActivityItem {
  id: number;
  at: Date;
  kind: 'permissions' | 'entity' | 'connection';
  text: string;
}
