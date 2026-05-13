import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { PagedResult } from '../models/lead.model';
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  MoveStageDto,
  TaskResponseDto,
  CreateTaskDto,
  UpdateTaskDto,
  ActivityResponseDto,
  UpdateAcquiredLeadDto,
} from '../models/workflow.model';
import { LeadTagModel, AssignTagsDto } from '../models/lead-tag.model';

@Injectable({ providedIn: 'root' })
export class WorkflowService {
  private readonly apiUrl = `${environment.apiUrl}/workflow`;

  constructor(private http: HttpClient) {}

  getAcquiredLeads(page = 1, pageSize = 100): Observable<ApiResponse<PagedResult<AcquiredLeadResponseDto>>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<PagedResult<AcquiredLeadResponseDto>>>(
      `${this.apiUrl}/acquired-leads`,
      { params }
    );
  }

  getAcquiredLead(id: number): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    return this.http.get<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${id}`
    );
  }

  getPipelineStages(): Observable<ApiResponse<PipelineStageResponseDto[]>> {
    return this.http.get<ApiResponse<PipelineStageResponseDto[]>>(
      `${this.apiUrl}/pipeline-stages`
    );
  }

  moveToStage(acquisitionId: number, stageId: number): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    const dto: MoveStageDto = { stageId };
    return this.http.put<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/stage`,
      dto
    );
  }

  getTasks(acquisitionId: number): Observable<ApiResponse<TaskResponseDto[]>> {
    return this.http.get<ApiResponse<TaskResponseDto[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tasks`
    );
  }

  createTask(acquisitionId: number, dto: CreateTaskDto): Observable<ApiResponse<TaskResponseDto>> {
    return this.http.post<ApiResponse<TaskResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tasks`,
      dto
    );
  }

  updateTask(taskId: number, dto: UpdateTaskDto): Observable<ApiResponse<TaskResponseDto>> {
    return this.http.put<ApiResponse<TaskResponseDto>>(
      `${this.apiUrl}/tasks/${taskId}`,
      dto
    );
  }

  completeTask(taskId: number): Observable<ApiResponse<void>> {
    return this.http.put<ApiResponse<void>>(
      `${this.apiUrl}/tasks/${taskId}/complete`,
      {}
    );
  }

  deleteTask(taskId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(
      `${this.apiUrl}/tasks/${taskId}`
    );
  }

  getActivities(acquisitionId: number): Observable<ApiResponse<ActivityResponseDto[]>> {
    return this.http.get<ApiResponse<ActivityResponseDto[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/activities`
    );
  }

  getAllTasks(
    page = 1,
    pageSize = 20,
    status?: string,
    priority?: string
  ): Observable<ApiResponse<PagedResult<TaskResponseDto>>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    if (status) params = params.set('status', status);
    if (priority) params = params.set('priority', priority);
    return this.http.get<ApiResponse<PagedResult<TaskResponseDto>>>(
      `${this.apiUrl}/tasks`,
      { params }
    );
  }

  updateAcquiredLead(acquisitionId: number, dto: UpdateAcquiredLeadDto): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    return this.http.put<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}`,
      dto
    );
  }

  getAcquisitionTags(acquisitionId: number): Observable<ApiResponse<LeadTagModel[]>> {
    return this.http.get<ApiResponse<LeadTagModel[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tags`
    );
  }

  assignTags(acquisitionId: number, dto: AssignTagsDto): Observable<ApiResponse<void>> {
    return this.http.post<ApiResponse<void>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tags`,
      dto
    );
  }
}
