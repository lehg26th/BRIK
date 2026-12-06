namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Current daily-submission streak status relative to the user's current Vietnam calendar day (UTC+7).
    /// </summary>
    public enum StreakStatus
    {
        Broken = 0,
        GracePeriod = 1,
        Active = 2
    }
}
