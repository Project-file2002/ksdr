using System.IO;

namespace KSDR.Services;

public static class LoggingService
{
    private static readonly string LogDir;
    private static readonly string CurrentLogPath;
    private static readonly int MaxLogFiles = 5;
    private static readonly object Lock = new();

    static LoggingService()
    {
        LogDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KSDR", "logs");
        Directory.CreateDirectory(LogDir);

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        CurrentLogPath = Path.Combine(LogDir, $"KSDR_{timestamp}.log");
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message) => Write("ERROR", message);

    public static void Exception(string context, Exception ex)
    {
        Write("FATAL", $"{context}: {ex.Message}");
        Write("FATAL", $"  Type: {ex.GetType().FullName}");
        Write("FATAL", $"  StackTrace: {ex.StackTrace}");

        if (ex.InnerException != null)
        {
            Write("FATAL", $"  Inner: {ex.InnerException.Message}");
            Write("FATAL", $"  Inner StackTrace: {ex.InnerException.StackTrace}");
        }
    }

    private static void Write(string level, string message)
    {
        try
        {
            lock (Lock)
            {
                var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
                File.AppendAllText(CurrentLogPath, line + Environment.NewLine);
                RotateLogs();
            }
        }
        catch
        {
        }
    }

    private static void RotateLogs()
    {
        try
        {
            var files = Directory.GetFiles(LogDir, "KSDR_*.log")
                .OrderByDescending(f => f)
                .ToList();

            while (files.Count > MaxLogFiles)
            {
                var old = files[^1];
                File.Delete(old);
                files.RemoveAt(files.Count - 1);
            }
        }
        catch
        {
        }
    }
}
