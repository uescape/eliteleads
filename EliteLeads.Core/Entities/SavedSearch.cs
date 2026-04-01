using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class SavedSearch
{
    public long SearchId { get; set; }

    public long UserId { get; set; }

    public string SearchName { get; set; } = null!;

    public string SearchCriteria { get; set; } = null!;

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
}
