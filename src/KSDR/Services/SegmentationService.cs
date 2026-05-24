using System.IO;
using OpenCvSharp;

namespace KSDR.Services;

public class SegmentationService
{
    private readonly CascadeClassifier? _faceCascade;

    public SegmentationService()
    {
        try
        {
            var haarPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "haarcascade_frontalface_default.xml");

            if (!File.Exists(haarPath))
            {
                LoggingService.Warn($"Haar cascade not found at: {haarPath}");
                _faceCascade = null;
                return;
            }

            _faceCascade = new CascadeClassifier(haarPath);
            LoggingService.Info("Face detection model loaded");
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Failed to load Haar cascade", ex);
            _faceCascade = null;
        }
    }

    public (byte[]? PhotoBytes, bool FaceDetected, byte[]? SignBytes, bool SignatureDetected)
        Segment(string imagePath)
    {
        try
        {
            using var src = Cv2.ImRead(imagePath, ImreadModes.Color);
            if (src.Empty())
            {
                LoggingService.Error($"Failed to load image: {imagePath}");
                return (null, false, null, false);
            }
            return SegmentMat(src);
        }
        catch (Exception ex)
        {
            LoggingService.Exception($"Image segmentation failed for {imagePath}", ex);
            return (null, false, null, false);
        }
    }

    private (byte[]? PhotoBytes, bool FaceDetected, byte[]? SignBytes, bool SignatureDetected)
        SegmentMat(Mat src)
    {
        using var gray = new Mat();
        Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);

        var photo = DetectFace(gray, src);
        var signature = DetectSignature(gray);

        return (photo, photo != null, signature, signature != null);
    }

    private byte[]? DetectFace(Mat gray, Mat color)
    {
        if (_faceCascade == null)
        {
            LoggingService.Warn("Face detection unavailable (no cascade model)");
            return null;
        }

        try
        {
            // Scale minSize relative to image so we don't accept tiny noise-faces on big scans.
            var minDim = Math.Max(60, Math.Min(gray.Width, gray.Height) / 12);
            var faces = _faceCascade.DetectMultiScale(gray, 1.1, 5, minSize: new Size(minDim, minDim));
            if (faces.Length == 0) return null;

            // Pick the largest detected face (most likely the real subject).
            var face = faces.OrderByDescending(f => (long)f.Width * f.Height).First();
            var paddingX = (int)(face.Width * 0.3);
            var paddingY = (int)(face.Height * 0.5);

            var x = Math.Max(0, face.X - paddingX);
            var y = Math.Max(0, face.Y - paddingY);
            var w = Math.Min(color.Width - x, face.Width + paddingX * 2);
            var h = Math.Min(color.Height - y, face.Height + paddingY * 2);

            var targetRatio = 7.0 / 9.0;
            var currentRatio = (double)w / h;

            if (currentRatio > targetRatio)
                h = (int)(w / targetRatio);
            else
                w = (int)(h * targetRatio);

            w = Math.Min(w, color.Width - x);
            h = Math.Min(h, color.Height - y);

            using var faceRoi = new Mat(color, new Rect(x, y, w, h));
            var result = EncodeJpeg(faceRoi);
            LoggingService.Info($"Face detected: ({face.X},{face.Y}) {face.Width}x{face.Height}");
            return result;
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Face detection error", ex);
            return null;
        }
    }

    private byte[]? DetectSignature(Mat gray)
    {
        try
        {
            var h = gray.Height;
            var w = gray.Width;
            var bottomHalf = new Mat(gray, new Rect(0, h * 2 / 5, w, h * 3 / 5));

            using var binary = new Mat();
            Cv2.Threshold(bottomHalf, binary, 0, 255, ThresholdTypes.BinaryInv | ThresholdTypes.Otsu);

            using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(5, 5));
            Cv2.MorphologyEx(binary, binary, MorphTypes.Close, kernel);

            Cv2.FindContours(binary, out var contours, out _,
                RetrievalModes.External, ContourApproximationModes.ApproxSimple);
            if (contours.Length == 0) return null;

            // Filter candidate contours: a real signature is wide-and-short and a small
            // fraction of the page (not the body silhouette or full text paragraph).
            var maxW = bottomHalf.Width * 0.85;
            var maxH = bottomHalf.Height * 0.55;
            var minArea = bottomHalf.Width * bottomHalf.Height * 0.001;

            var ranked = contours
                .Select(c => new { Contour = c, Rect = Cv2.BoundingRect(c), Area = Cv2.ContourArea(c) })
                .Where(r => r.Rect.Width >= 30 && r.Rect.Height >= 20)
                .Where(r => r.Rect.Width <= maxW && r.Rect.Height <= maxH)
                .Where(r => r.Area >= minArea)
                .Where(r => (double)r.Rect.Width / Math.Max(1, r.Rect.Height) >= 1.2)
                .OrderByDescending(r => r.Area)
                .ToList();

            if (ranked.Count == 0) return null;
            var rect = ranked[0].Rect;

            var pad = 15;
            var sx = Math.Max(0, rect.X - pad);
            var sy = Math.Max(0, rect.Y - pad);
            var sw = Math.Min(bottomHalf.Width - sx, rect.Width + pad * 2);
            var sh = Math.Min(bottomHalf.Height - sy, rect.Height + pad * 2);

            using var signRoi = new Mat(bottomHalf, new Rect(sx, sy, sw, sh));
            var result = EncodeJpeg(signRoi);
            LoggingService.Info($"Signature detected: ({rect.X},{rect.Y}) {rect.Width}x{rect.Height}");
            return result;
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Signature detection error", ex);
            return null;
        }
    }

    private static byte[] EncodeJpeg(Mat mat)
    {
        var param = new int[] { (int)ImwriteFlags.JpegQuality, 92 };
        return mat.ImEncode(".jpg", param);
    }
}
