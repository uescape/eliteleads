export interface Lookup {
  id: number;
  typeCode: string;
  subTypeCode?: string;
  displayText: string;
  valueText?: string;
  description?: string;
  customParam?: string;
  parentId?: number;
  parentDisplayText?: string;
  isActive: boolean;
  createdOn?: string;
}

export interface CreateLookupRequest {
  typeCode: string;
  subTypeCode?: string;
  displayText: string;
  valueText?: string;
  description?: string;
  customParam?: string;
  parentId?: number;
  isActive: boolean;
}

export interface UpdateLookupRequest {
  subTypeCode?: string;
  displayText?: string;
  valueText?: string;
  description?: string;
  customParam?: string;
  parentId?: number;
  isActive?: boolean;
}
