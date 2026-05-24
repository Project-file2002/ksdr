namespace KSDR.Models;

public class LicenseInfo
{
    public bool IsActivated { get; set; }
    public bool IsTrial { get; set; }
    public int TrialImagesUsed { get; set; }
    public const int MaxTrialImages = 30;
    public DateTime? TrialStartDate { get; set; }
    public string? LicensedTo { get; set; }
    public bool IsTrialExpired => TrialStartDate.HasValue &&
        (DateTime.UtcNow - TrialStartDate.Value).TotalDays > 15;

    public int TrialImagesRemaining => MaxTrialImages - TrialImagesUsed;
    public bool CanProcess => IsActivated || (IsTrial && !IsTrialExpired && TrialImagesUsed < MaxTrialImages);
}
