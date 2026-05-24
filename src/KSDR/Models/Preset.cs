namespace KSDR.Models;

public record Preset
{
    public string Name { get; init; } = string.Empty;
    public int MaxPhotoSizeKB { get; init; }
    public int PhotoWidth { get; init; }
    public int PhotoHeight { get; init; }
    public int MaxSignSizeKB { get; init; }
    public int SignWidth { get; init; }
    public int SignHeight { get; init; }
    public bool IsCustom { get; init; }

    public override string ToString() => Name;
}
