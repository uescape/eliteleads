using Microsoft.AspNetCore.Mvc;
using EliteLeads.Web.ViewModels;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Web.ViewComponents
{
    public class SidebarViewComponent : ViewComponent
    {
        public SidebarViewComponent()
        {
        }

        public IViewComponentResult Invoke()
        {
            // Mock menu list since DB has no data yet
            var menuItems = new List<MenuViewModel>
            {
                // ==========================================
                // 1. ANALYTICS & STRATEGY (Vibrant Blue)
                // ==========================================
                new MenuViewModel {
                    Id = 1, Name = "Insights", Icon = "bi-grid-1x2-fill text-primary", Order = 1,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 11, Name = "Global Dashboard", Path = "/Dashboard/", Order = 1 },
                        new MenuViewModel { Id = 12, Name = "Agency Performance", Path = "/Dashboard/Agency", Order = 2 },
                        new MenuViewModel { Id = 13, Name = "Lead Velocity", Path = "/Dashboard/Velocity", Order = 3 },
                        new MenuViewModel { Id = 14, Name = "Conversion Reports", Path = "/Dashboard/Reports", Order = 4 }
                    }
                },

                // ==========================================
                // 2. LEAD MANAGEMENT (Vibrant Green - Money/Growth)
                // ==========================================
                new MenuViewModel {
                    Id = 2, Name = "Lead Center", Icon = "bi-funnel-fill text-success", Order = 2,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 20, Name = "Search", Path = "/Leads/Search", Order = 1 },
                        new MenuViewModel { Id = 21, Name = "My Active Pipeline", Path = "/Leads/Active", Order = 1 },
                        new MenuViewModel { Id = 22, Name = "Unassigned Pool", Path = "/Leads/Unassigned", Order = 2 },
                        new MenuViewModel { Id = 23, Name = "Task Scheduler", Path = "/Leads/Tasks", Order = 3 },
                        new MenuViewModel { Id = 24, Name = "Lost & Archived", Path = "/Leads/Archive", Order = 4 }
                    }
                },

                // ==========================================
                // 3. INVENTORY & LISTINGS (Vibrant Cyan)
                // ==========================================
                new MenuViewModel {
                    Id = 3, Name = "Inventory", Icon = "bi-building-fill text-info", Order = 3,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 31, Name = "Live Listings", Path = "/Listings/List", Order = 1 },
                        new MenuViewModel { Id = 32, Name = "Interactive Map", Path = "/Listings/Map", Order = 2 },
                        new MenuViewModel { Id = 33, Name = "Inventory Logs", Path = "/Listings/Logs", Order = 3 }
                    }
                },

                // ==========================================
                // 4. DATA INGESTION (Vibrant Orange/Warning)
                // ==========================================
                new MenuViewModel {
                    Id = 4, Name = "Data", Icon = "bi-plugin text-warning", Order = 4,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 41, Name = "API Configuration", Path = "/Data/Api", Order = 1 },
                        new MenuViewModel { Id = 42, Name = "Webhook Monitor", Path = "/Data/Webhooks", Order = 2 },
                        new MenuViewModel { Id = 43, Name = "Bulk Import Hub", Path = "/Data/Import", Order = 3 },
                        new MenuViewModel { Id = 44, Name = "Source Mapping", Path = "/Data/Sources", Order = 4 }
                    }
                },

                // ==========================================
                // 5. PARTNER NETWORK (Vibrant Indigo)
                // ==========================================
                new MenuViewModel {
                    Id = 5, Name = "Agencies", Icon = "bi-briefcase-fill text-indigo", Order = 5,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 51, Name = "Agency Directory", Path = "/Agencies/List", Order = 1 },
                        new MenuViewModel { Id = 52, Name = "Commission Manager", Path = "/Agencies/Rules", Order = 2 },
                        new MenuViewModel { Id = 53, Name = "Payout Records", Path = "/Agencies/Payouts", Order = 3 }
                    }
                },

                // ==========================================
                // 6. SYSTEM ADMINISTRATION (Vibrant Red/Danger)
                // ==========================================
                new MenuViewModel {
                    Id = 6, Name = "Settings", Icon = "bi-gear-wide-connected text-danger", Order = 6,
                    Children = new List<MenuViewModel> {
                        new MenuViewModel { Id = 61, Name = "Staff Accounts", Path = "/Admin/Users", Order = 1 },
                        new MenuViewModel { Id = 62, Name = "Roles & RBAC", Path = "/Admin/Roles", Order = 2 },
                        new MenuViewModel { Id = 63, Name = "System Audit Trail", Path = "/Admin/Logs", Order = 3 },
                        new MenuViewModel { Id = 64, Name = "Global Config", Path = "/Admin/Config", Order = 4 }
                    }
                }
            };

            return View(menuItems);
        }
    }
}
