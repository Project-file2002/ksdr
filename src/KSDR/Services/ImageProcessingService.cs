using KSDR.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace KSDR.Services;

public class ImageProcessingService
{
    private readonly SegmentationService _segmentation;
    private readonly CompressionService _compression;

    public ImageProcessingService(SegmentationService segmentation, CompressionService compression)
    {
        _segmentation = segmentation;
        _compression = compression;
    }

    public ProcessResult Process(string imagePath, Preset preset)
    {
        LoggingService.Info($"Processing: {imagePath} with preset: {preset.Name}");

        var sw = System.Diagnostics.Stopwatch.StartNew();

        byte[] photoBytes;
        byte[] signBytes;
        bool faceDetected, signatureDetected;

        try
        {
            var (pBytes, fDetected, sBytes, sDetected) =
                _segmentation.Segment(imagePath);

            faceDetected = fDetected;
            signatureDetected = sDetected;

            using var sourceImage = Image.Load<Rgba32>(imagePath);

            if (pBytes != null)
            {
                photoBytes = pBytes;
                LoggingService.Info("Face detected, using segmented photo");
            }
            else
            {
                LoggingService.Warn("No face detected, using full image for photo");
                photoBytes = _compression.CompressToTarget(
                    sourceImage, preset.PhotoWidth, preset.PhotoHeight, preset.MaxPhotoSizeKB);
            }

            if (sBytes != null)
            {
                signBytes = sBytes;
                LoggingService.Info("Signature detected, using segmented signature");
            }
            else
            {
                LoggingService.Warn("No signature detected, using full image for signature");
                signBytes = _compression.CompressToTarget(
                    sourceImage, preset.SignWidth, preset.SignHeight, preset.MaxSignSizeKB);
            }

            using var photoImage = Image.Load<Rgba32>(photoBytes);
            using var signImage = Image.Load<Rgba32>(signBytes);

            var compressedPhoto = _compression.CompressToTarget(
                photoImage, preset.PhotoWidth, preset.PhotoHeight, preset.MaxPhotoSizeKB);

            var compressedSign = _compression.CompressToTarget(
                signImage, preset.SignWidth, preset.SignHeight, preset.MaxSignSizeKB);

            sw.Stop();
            LoggingService.Info($"Processing complete in {sw.ElapsedMilliseconds}ms");
            LoggingService.Info($"Photo: {compressedPhoto.Length / 1024}KB / {preset.MaxPhotoSizeKB}KB, " +
                                $"Sign: {compressedSign.Length / 1024}KB / {preset.MaxSignSizeKB}KB");

            return new ProcessResult
            {
                PhotoImage = Image.Load<Rgba32>(compressedPhoto),
                SignImage = Image.Load<Rgba32>(compressedSign),
                PhotoSizeKB = compressedPhoto.Length / 1024,
                SignSizeKB = compressedSign.Length / 1024,
                PhotoTargetKB = preset.MaxPhotoSizeKB,
                SignTargetKB = preset.MaxSignSizeKB,
                PhotoTargetWidth = preset.PhotoWidth,
                PhotoTargetHeight = preset.PhotoHeight,
                SignTargetWidth = preset.SignWidth,
                SignTargetHeight = preset.SignHeight,
                FaceDetected = faceDetected,
                SignatureDetected = signatureDetected
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            LoggingService.Exception($"Image processing failed after {sw.ElapsedMilliseconds}ms", ex);
            throw;
        }
    }
}
