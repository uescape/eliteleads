export interface CampaignResponseDto {
  campaignId: number;
  agencyId: number;
  name: string;
  description?: string;
  startDate?: string;
  endDate?: string;
  status: 'Draft' | 'Active' | 'Paused' | 'Completed';
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateCampaignDto {
  name: string;
  description?: string;
  startDate?: string;
  endDate?: string;
}

export interface UpdateCampaignDto {
  name?: string;
  description?: string;
  startDate?: string;
  endDate?: string;
  status?: 'Draft' | 'Active' | 'Paused' | 'Completed';
}

export interface CampaignProgressDto {
  campaignId: number;
  campaignName: string;
  totalLeads: number;
  wonLeads: number;
  lostLeads: number;
  activeTasks: number;
  completedTasks: number;
}
