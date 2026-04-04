namespace EliteLeads.Common.Exceptions;

public class FeatureNotAvailableException : Exception
{
    public string Feature { get; }
    public string CurrentPlan { get; }

    public FeatureNotAvailableException(string feature, string currentPlan)
        : base($"The '{feature}' feature is not available on the {currentPlan} plan.")
    {
        Feature = feature;
        CurrentPlan = currentPlan;
    }
}
