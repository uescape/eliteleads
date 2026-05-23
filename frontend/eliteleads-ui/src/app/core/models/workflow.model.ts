import { LeadTagModel } from './lead-tag.model';

export interface AcquiredLeadResponseDto {
  acquisitionId: number;
  leadId?: number;
  firstName?: string;
  lastName?: string;
  email?: string;
  phone?: string;
  title?: string;
  ownerId: number;
  ownerName?: string;
  agencyId?: number;
  pipelineStageId?: number;
  pipelineStageName?: string;
  campaignId?: number;
  acquiredAt?: string;
  // Deal fields
  estimatedValue?: number;
  currency?: string;
  expectedCloseDate?: string;
  probability?: number;
  wonAt?: string;
  lostAt?: string;
  lostReason?: string;
  lastContactedAt?: string;
  nextFollowUpAt?: string;
  // Lead enrichment
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  companyName?: string;
  sourceName?: string;
  mobilePhone?: string;
  linkedInUrl?: string;
  city?: string;
  state?: string;
  country?: string;
  industry?: string;
  department?: string;
  website?: string;
  tags?: LeadTagModel[];
}

export interface UpdateAcquiredLeadDto {
  estimatedValue?: number;
  currency?: string;
  expectedCloseDate?: string | null;
  probability?: number;
  lostReason?: string;
  lastContactedAt?: string | null;
  nextFollowUpAt?: string | null;
}

export interface PipelineStageResponseDto {
  stageId: number;
  agencyId?: number;
  stageName: string;
  displayOrder: number;
  color?: string;
  isWon: boolean;
  isLost: boolean;
}

export interface MoveStageDto {
  stageId: number;
}

export interface TaskResponseDto {
  taskId: number;
  acquiredLeadId: number;
  agencyId?: number;
  campaignId?: number;
  assignedToUserId: number;
  assignedToName?: string;
  leadFirstName?: string;
  leadLastName?: string;
  title: string;
  description?: string;
  dueDate?: string;
  priority: 'Low' | 'Medium' | 'High' | 'Critical';
  status: 'Pending' | 'InProgress' | 'Done';
  completedAt?: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateTaskDto {
  title: string;
  description?: string;
  dueDate?: string;
  priority: 'Low' | 'Medium' | 'High' | 'Critical';
  assignedToUserId: number;
  campaignId?: number;
}

export interface UpdateTaskDto {
  title?: string;
  description?: string;
  dueDate?: string;
  priority?: 'Low' | 'Medium' | 'High' | 'Critical';
  status?: 'Pending' | 'InProgress' | 'Done';
  assignedToUserId?: number;
}

export interface ActivityResponseDto {
  activityId: number;
  acquiredLeadId: number;
  userId: number;
  userName?: string;
  activityType: string;
  oldValue?: string;
  newValue?: string;
  notes?: string;
  createdAt: string;
}
