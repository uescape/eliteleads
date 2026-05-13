export interface LeadTagModel {
  tagId: number;
  agencyId?: number;
  name: string;
  color?: string;
}

export interface CreateLeadTagDto {
  name: string;
  color?: string;
}

export interface AssignTagsDto {
  tagIds: number[];
}
