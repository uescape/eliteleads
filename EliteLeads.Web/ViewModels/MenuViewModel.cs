using System.Collections.Generic;

namespace EliteLeads.Web.ViewModels
{
    public class MenuViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Path { get; set; }
        public string? Icon { get; set; }
        public long? ParentId { get; set; }
        public int? Order { get; set; }
        public List<MenuViewModel> Children { get; set; } = new List<MenuViewModel>();
    }
}
