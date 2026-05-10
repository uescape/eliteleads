namespace EliteLeads.Domain.Entities;

public class LeadAcquisitionTag
{
    public long AcquisitionId { get; set; }
    public long TagId { get; set; }

    public virtual LeadAcquisition Acquisition { get; set; } = null!;
    public virtual LeadTag Tag { get; set; } = null!;
}
