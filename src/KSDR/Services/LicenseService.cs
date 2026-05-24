using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KSDR.Models;

namespace KSDR.Services;

public class LicenseService
{
    private readonly string _licensePath;
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("KSDR-2024-SECRET-KEY-32BYTES!!");
    private static readonly byte[] Iv = Encoding.UTF8.GetBytes("KSDR-INIT-VECTOR")[..16];

    public LicenseInfo CurrentLicense { get; private set; } = new();

    public LicenseService()
    {
        _licensePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KSDR", "license.dat");
        LoadLicense();
    }

    public bool TryActivate(string licenseKey)
    {
        try
        {
            var hwid = HwIdService.GetHardwareId();
            var expected = GenerateLicenseKey(hwid);

            if (licenseKey.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                CurrentLicense = new LicenseInfo
                {
                    IsActivated = true,
                    IsTrial = false,
                    LicensedTo = "Licensed User"
                };
                SaveLicense();
                LoggingService.Info("License activated successfully");
                return true;
            }

            LoggingService.Warn("Invalid license key attempt");
            return false;
        }
        catch (Exception ex)
        {
            LoggingService.Exception("License activation failed", ex);
            return false;
        }
    }

    public void UseTrialImage()
    {
        if (!CurrentLicense.IsTrial)
        {
            CurrentLicense = new LicenseInfo
            {
                IsTrial = true,
                TrialStartDate = DateTime.UtcNow,
                TrialImagesUsed = 1
            };
            LoggingService.Info("Trial started (first image processed)");
        }
        else
        {
            CurrentLicense.TrialImagesUsed++;
            LoggingService.Info($"Trial image used: {CurrentLicense.TrialImagesUsed}/{LicenseInfo.MaxTrialImages}");
        }
        SaveLicense();
    }

    public bool CanProcess()
    {
        if (CurrentLicense.IsActivated) return true;
        if (!CurrentLicense.IsTrial) return true;
        if (CurrentLicense.IsTrialExpired)
        {
            LoggingService.Warn("Trial expired (15 days)");
            return false;
        }
        if (CurrentLicense.TrialImagesUsed >= LicenseInfo.MaxTrialImages)
        {
            LoggingService.Warn($"Trial image limit reached ({LicenseInfo.MaxTrialImages})");
            return false;
        }
        return true;
    }

    public static string GenerateLicenseKey(string hwid)
    {
        using var aes = Aes.Create();
        aes.Key = Key;
        aes.IV = Iv;
        using var encryptor = aes.CreateEncryptor();
        var input = Encoding.UTF8.GetBytes(hwid);
        var encrypted = encryptor.TransformFinalBlock(input, 0, input.Length);
        var result = Convert.ToBase64String(encrypted)
            .Replace("/", "8")
            .Replace("+", "9")
            .Replace("=", "7");
        return $"KSDR-{result[..20].ToUpperInvariant()}";
    }

    private void LoadLicense()
    {
        try
        {
            if (!File.Exists(_licensePath))
            {
                LoggingService.Info("No license file found, starting in trial mode");
                return;
            }

            var json = File.ReadAllText(_licensePath);
            var data = JsonSerializer.Deserialize<LicenseData>(json);
            if (data != null)
            {
                CurrentLicense = new LicenseInfo
                {
                    IsActivated = data.IsActivated,
                    IsTrial = data.IsTrial,
                    TrialImagesUsed = data.TrialImagesUsed,
                    TrialStartDate = data.TrialStartDate,
                    LicensedTo = data.LicensedTo
                };

                if (data.IsActivated)
                    LoggingService.Info("License loaded: Activated");
                else
                    LoggingService.Info($"License loaded: Trial ({CurrentLicense.TrialImagesUsed}/{LicenseInfo.MaxTrialImages})");
            }
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Failed to load license file", ex);
            CurrentLicense = new LicenseInfo();
        }
    }

    private void SaveLicense()
    {
        try
        {
            var dir = Path.GetDirectoryName(_licensePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var data = new LicenseData
            {
                IsActivated = CurrentLicense.IsActivated,
                IsTrial = CurrentLicense.IsTrial,
                TrialImagesUsed = CurrentLicense.TrialImagesUsed,
                TrialStartDate = CurrentLicense.TrialStartDate,
                LicensedTo = CurrentLicense.LicensedTo
            };
            File.WriteAllText(_licensePath, JsonSerializer.Serialize(data));
            LoggingService.Info("License state saved");
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Failed to save license file", ex);
        }
    }

    private class LicenseData
    {
        public bool IsActivated { get; set; }
        public bool IsTrial { get; set; }
        public int TrialImagesUsed { get; set; }
        public DateTime? TrialStartDate { get; set; }
        public string? LicensedTo { get; set; }
    }
}
