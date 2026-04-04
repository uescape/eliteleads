namespace EliteLeads.Common.Exceptions;

public class QuotaExceededException : Exception
{
    public string CurrentPlan { get; }
    public int QuotaUsed { get; }
    public int QuotaMax { get; }

    public QuotaExceededException(string currentPlan, int quotaUsed, int quotaMax)
        : base($"Lead quota exceeded ({quotaUsed}/{quotaMax}) on the {currentPlan} plan.")
    {
        CurrentPlan = currentPlan;
        QuotaUsed = quotaUsed;
        QuotaMax = quotaMax;
    }
}
