using System.Collections.ObjectModel;
using KSDR.Models;

namespace KSDR.Services;

public class PresetManager
{
    public ObservableCollection<Preset> Presets { get; } = new()
    {
        new Preset
        {
            Name = "MPOnline UG/PG",
            MaxPhotoSizeKB = 50, PhotoWidth = 200, PhotoHeight = 250,
            MaxSignSizeKB = 20, SignWidth = 150, SignHeight = 100
        },
        new Preset
        {
            Name = "MP ESB (Vyapam)",
            MaxPhotoSizeKB = 80, PhotoWidth = 350, PhotoHeight = 450,
            MaxSignSizeKB = 30, SignWidth = 200, SignHeight = 120
        },
        new Preset
        {
            Name = "Aadhaar Enrolment",
            MaxPhotoSizeKB = 100, PhotoWidth = 300, PhotoHeight = 350,
            MaxSignSizeKB = 40, SignWidth = 220, SignHeight = 140
        },
        new Preset
        {
            Name = "Custom",
            MaxPhotoSizeKB = 50, PhotoWidth = 200, PhotoHeight = 250,
            MaxSignSizeKB = 20, SignWidth = 150, SignHeight = 100,
            IsCustom = true
        }
    };

    public Preset DefaultPreset => Presets[1];

    public Preset? GetPreset(string name) =>
        Presets.FirstOrDefault(p => p.Name == name);

    public void UpdateCustom(Preset custom)
    {
        var existing = Presets.FirstOrDefault(p => p.IsCustom);
        if (existing != null)
        {
            var idx = Presets.IndexOf(existing);
            if (idx >= 0)
                Presets[idx] = custom;
        }
    }
}
