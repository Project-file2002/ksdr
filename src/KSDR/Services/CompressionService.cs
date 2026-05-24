using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace KSDR.Services;

public class CompressionService
{
    public byte[] CompressToTarget(Image source, int targetWidth, int targetHeight, int maxSizeKB)
    {
        using var resized = source.Clone(ctx =>
        {
            ctx.Resize(new ResizeOptions
            {
                Size = new Size(targetWidth, targetHeight),
                Mode = ResizeMode.Stretch
            });
        });

        var maxBytes = maxSizeKB * 1024;
        var safetyMargin = 2 * 1024;
        var targetBytes = maxBytes - safetyMargin;

        int low = 5, high = 95;
        int bestQuality = 95;
        byte[]? bestBytes = null;

        while (low <= high)
        {
            var mid = (low + high) / 2;
            var quality = Math.Clamp(mid, 5, 95);

            using var ms = new MemoryStream();
            var encoder = new JpegEncoder { Quality = quality };
            resized.Save(ms, encoder);
            var bytes = ms.ToArray();

            if (bytes.Length <= targetBytes)
            {
                bestBytes = bytes;
                bestQuality = quality;
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        if (bestBytes != null && bestBytes.Length <= maxBytes)
        {
            LoggingService.Info($"Compressed to {bestBytes.Length / 1024}KB (quality={bestQuality}, target={maxSizeKB}KB)");
            return bestBytes;
        }

        LoggingService.Warn($"Could not reach target size ({maxSizeKB}KB), forcing minimum quality");
        using var finalMs = new MemoryStream();
        var finalEncoder = new JpegEncoder { Quality = 10 };
        resized.Save(finalMs, finalEncoder);
        var forced = finalMs.ToArray();
        LoggingService.Info($"Forced compression: {forced.Length / 1024}KB (quality=10)");
        return forced;
    }
}
