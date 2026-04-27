import { Injectable } from '@angular/core';

export interface HelpTopic {
  id: string;
  title: string;
  category: string;
  description: string;
  content: string;
  keywords: string[];
  icon: string;
}

@Injectable({
  providedIn: 'root'
})
export class HelpService {
  private helpTopics: HelpTopic[] = [
    // Getting Started
    {
      id: 'registration',
      title: 'Registration & Profile Setup',
      category: 'Getting Started',
      description: 'Create your EliteLeads account and set up your profile',
      content: `
        <h3>How to Register</h3>
        <ol>
          <li>Click "Sign Up" on the landing page</li>
          <li>Enter your email and password</li>
          <li>Verify your email address</li>
          <li>Complete your profile with company name and phone</li>
        </ol>
      `,
      keywords: ['register', 'signup', 'account', 'profile'],
      icon: 'pi pi-user'
    },
    {
      id: 'team-invitation',
      title: 'Invite Team Members',
      category: 'Getting Started',
      description: 'Add team members to your EliteLeads account',
      content: `
        <h3>How to Invite Team Members</h3>
        <ol>
          <li>Go to Settings > Team Members</li>
          <li>Click "Invite Member"</li>
          <li>Enter their email address</li>
          <li>Select their role (Sales Rep, Manager, Admin)</li>
          <li>Send invitation</li>
        </ol>
      `,
      keywords: ['team', 'invite', 'member', 'user'],
      icon: 'pi pi-users'
    },
    // Lead Management
    {
      id: 'import-leads',
      title: 'Import Leads',
      category: 'Lead Management',
      description: 'Add leads to your account via CSV upload or API',
      content: `
        <h3>How to Import Leads</h3>
        <p>EliteLeads supports bulk lead import via CSV file.</p>
        <ol>
          <li>Go to Data Integration > Bulk Import</li>
          <li>Download the CSV template</li>
          <li>Fill in your lead data</li>
          <li>Upload the file</li>
          <li>Map columns to lead fields</li>
          <li>Review and confirm import</li>
        </ol>
      `,
      keywords: ['import', 'upload', 'csv', 'bulk', 'leads'],
      icon: 'pi pi-upload'
    },
    {
      id: 'pipeline-management',
      title: 'Manage Your Pipeline',
      category: 'Lead Management',
      description: 'Organize leads through stages and track progress',
      content: `
        <h3>Pipeline Stages</h3>
        <p>The default pipeline includes these stages:</p>
        <ul>
          <li><strong>New</strong> - Recently added leads</li>
          <li><strong>Contacted</strong> - Initial contact made</li>
          <li><strong>Qualified</strong> - Meets requirements</li>
          <li><strong>Proposal</strong> - Proposal sent</li>
          <li><strong>Negotiation</strong> - Terms discussed</li>
          <li><strong>Won</strong> - Deal closed</li>
          <li><strong>Lost</strong> - Deal lost</li>
        </ul>
      `,
      keywords: ['pipeline', 'stage', 'kanban', 'workflow'],
      icon: 'pi pi-sitemap'
    },
    // Campaigns
    {
      id: 'create-campaign',
      title: 'Create a Campaign',
      category: 'Campaigns',
      description: 'Launch marketing or sales campaigns',
      content: `
        <h3>How to Create a Campaign</h3>
        <ol>
          <li>Go to Leads > Campaigns</li>
          <li>Click "New Campaign"</li>
          <li>Enter campaign name and description</li>
          <li>Set campaign type (Email, Phone, etc.)</li>
          <li>Add leads to campaign</li>
          <li>Launch campaign</li>
        </ol>
      `,
      keywords: ['campaign', 'create', 'launch', 'marketing'],
      icon: 'pi pi-send'
    },
    // Marketplace
    {
      id: 'browse-marketplace',
      title: 'Browse the Marketplace',
      category: 'Marketplace',
      description: 'Find and purchase high-quality leads',
      content: `
        <h3>How to Browse Leads</h3>
        <ol>
          <li>Go to Marketplace</li>
          <li>Filter by industry, location, company size</li>
          <li>View lead preview</li>
          <li>Check pricing and credits required</li>
          <li>Click "Purchase" to add to your account</li>
        </ol>
      `,
      keywords: ['marketplace', 'purchase', 'browse', 'leads'],
      icon: 'pi pi-shopping-cart'
    },
    // Reports & Analytics
    {
      id: 'view-insights',
      title: 'View Insights & Reports',
      category: 'Reports',
      description: 'Track performance metrics and analytics',
      content: `
        <h3>Available Reports</h3>
        <ul>
          <li><strong>Dashboard</strong> - Overview of key metrics</li>
          <li><strong>Lead Velocity</strong> - How fast leads move through pipeline</li>
          <li><strong>Conversion Rates</strong> - Win/loss analysis</li>
          <li><strong>Performance by Source</strong> - Which sources perform best</li>
        </ul>
      `,
      keywords: ['insights', 'reports', 'analytics', 'dashboard'],
      icon: 'pi pi-chart-bar'
    }
  ];

  getTopics(): HelpTopic[] {
    return this.helpTopics;
  }

  getTopicById(id: string): HelpTopic | undefined {
    return this.helpTopics.find(t => t.id === id);
  }

  getTopicsByCategory(category: string): HelpTopic[] {
    return this.helpTopics.filter(t => t.category === category);
  }

  getCategories(): string[] {
    return Array.from(new Set(this.helpTopics.map(t => t.category)));
  }

  searchTopics(searchTerm: string): HelpTopic[] {
    const term = searchTerm.toLowerCase();
    return this.helpTopics.filter(
      topic =>
        topic.title.toLowerCase().includes(term) ||
        topic.description.toLowerCase().includes(term) ||
        topic.keywords.some(k => k.toLowerCase().includes(term))
    );
  }
}
