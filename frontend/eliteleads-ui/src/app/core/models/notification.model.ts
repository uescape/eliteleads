export interface NotificationDto {
  notificationId: number;
  type: 'TaskAssigned' | 'LeadAssigned' | 'StageChanged' | 'CampaignUpdated' | 'NoteAdded' | string;
  title: string;
  message: string;
  entityType?: 'Lead' | 'Campaign' | 'Task' | string;
  entityId?: number;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationPage {
  items: NotificationDto[];
  totalCount: number;
  page: number;
  pageSize: number;
}
