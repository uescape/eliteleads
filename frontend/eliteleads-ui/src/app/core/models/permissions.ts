// frontend/eliteleads-ui/src/app/core/models/permissions.ts

export const Permissions = {
  // Lead Center
  ViewLeads:           'leads.view',
  ManageLeads:         'leads.manage',
  AssignLeads:         'leads.assign',
  ImportLeads:         'leads.import',
  // Campaigns
  ViewCampaigns:       'campaigns.view',
  ManageCampaigns:     'campaigns.manage',
  // Tasks
  ViewTasks:           'tasks.view',
  ManageTasks:         'tasks.manage',
  AssignTasks:         'tasks.assign',
  // Reports
  ViewReports:         'reports.view',
  ViewAgencyReport:    'reports.agency',
  // Admin
  ManageUsers:         'admin.users',
  ManageRoles:         'admin.roles',
  ManageConfig:        'admin.config',
  ViewAuditTrail:      'admin.audit',
  // Data
  ManageIntegrations:  'data.integrations',
  // Platform (SuperAdmin only)
  ManagePlatform:      'platform.manage',
  ManageAgencies:      'platform.agencies',
  UploadPlatformLeads: 'platform.leads.upload',
  ManageSubscriptions: 'platform.subscriptions',
} as const;

export type Permission = typeof Permissions[keyof typeof Permissions];
