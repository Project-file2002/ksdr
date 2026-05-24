using SixLabors.ImageSharp;

namespace KSDR.Models;

public class ProcessResult
{
    public required Image PhotoImage { get; init; }
    public required Image SignImage { get; init; }
    public int PhotoSizeKB { get; set; }
    public int SignSizeKB { get; set; }
    public int PhotoTargetKB { get; init; }
    public int SignTargetKB { get; init; }
    public int PhotoTargetWidth { get; init; }
    public int PhotoTargetHeight { get; init; }
    public int SignTargetWidth { get; init; }
    public int SignTargetHeight { get; init; }
    public bool FaceDetected { get; init; }
    public bool SignatureDetected { get; init; }
}
