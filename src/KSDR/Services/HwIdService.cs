using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace KSDR.Services;

public static class HwIdService
{
    public static string GetHardwareId()
    {
        var parts = new List<string>();

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessorId FROM Win32_Processor");
            foreach (var obj in searcher.Get())
            {
                var id = obj["ProcessorId"]?.ToString();
                if (!string.IsNullOrEmpty(id)) parts.Add(id);
            }
        }
        catch (Exception ex)
        {
            LoggingService.Warn($"Failed to read ProcessorId: {ex.Message}");
            parts.Add("CPU_UNKNOWN");
        }

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT SerialNumber FROM Win32_BaseBoard");
            foreach (var obj in searcher.Get())
            {
                var sn = obj["SerialNumber"]?.ToString();
                if (!string.IsNullOrEmpty(sn)) parts.Add(sn);
            }
        }
        catch (Exception ex)
        {
            LoggingService.Warn($"Failed to read BaseBoard Serial: {ex.Message}");
            parts.Add("MBO_UNKNOWN");
        }

        var raw = string.Join("-", parts);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        var hwid = Convert.ToHexString(hash)[..16].ToUpperInvariant();
        LoggingService.Info($"HWID generated: {hwid}");
        return hwid;
    }
}
