namespace EliteLeads.Domain.Entities;

public class Lookup
{
    public long Id { get; set; }
    public string TypeCode { get; set; } = null!;
    public string? SubTypeCode { get; set; }
    public string DisplayText { get; set; } = null!;
    public string? ValueText { get; set; }
    public string? Description { get; set; }
    public string? CustomParam { get; set; }
    public long? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedBy { get; set; }
    public DateTime? CreatedOn { get; set; }
    public long? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public long? AgencyId { get; set; }
    public long? UserId { get; set; }
    public long? MasterLookupId { get; set; }
    public bool IsCustom { get; set; } = false;

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser? UserNavigation { get; set; }
    public virtual Lookup? MasterLookup { get; set; }

    public virtual Lookup? Parent { get; set; }
    public virtual ICollection<Lookup> Children { get; set; } = new List<Lookup>();
    public virtual ApplicationUser? CreatedByNavigation { get; set; }
    public virtual ApplicationUser? ModifiedByNavigation { get; set; }
}
