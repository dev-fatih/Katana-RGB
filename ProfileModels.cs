using System;
using System.IO;
using System.Text.Json;

namespace KatanaRGB;

public sealed class KeyboardProfile
{
    public string Name { get; set; } = "Profile 1";
    public LightingMode Mode { get; set; } = LightingMode.Wave;
    public bool UseRainbow { get; set; } = true;
    public string SteadyColorHex { get; set; } = "#E5253F";
    public string[] ZoneColorsHex { get; set; } = ["#E5253F", "#FF6B00", "#00D4FF", "#8A2BE2"];
    public LightSpeed Speed { get; set; } = LightSpeed.Medium;
    public WaveDirection Direction { get; set; } = WaveDirection.Left;
    public int Brightness { get; set; } = 100;

    public KeyboardProfile Clone() => new()
    {
        Name = Name,
        Mode = Mode,
        UseRainbow = UseRainbow,
        SteadyColorHex = SteadyColorHex,
        ZoneColorsHex = (string[])ZoneColorsHex.Clone(),
        Speed = Speed,
        Direction = Direction,
        Brightness = Brightness
    };
}

public sealed class AppSettings
{
    public int ActiveProfileIndex { get; set; } = 0;
    public bool SaveToFlash { get; set; } = true;
    public KeyboardProfile[] Profiles { get; set; } =
    [
        new KeyboardProfile
        {
            Name = "Profile 1",
            Mode = LightingMode.Wave,
            UseRainbow = true,
            SteadyColorHex = "#E5253F",
            ZoneColorsHex = ["#E5253F", "#FF5500", "#00C2FF", "#9B30FF"],
            Speed = LightSpeed.Medium,
            Direction = WaveDirection.Left,
            Brightness = 100
        },
        new KeyboardProfile
        {
            Name = "Profile 2",
            Mode = LightingMode.Steady,
            UseRainbow = false,
            SteadyColorHex = "#E5253F",
            ZoneColorsHex = ["#E5253F", "#E5253F", "#E5253F", "#E5253F"],
            Speed = LightSpeed.Medium,
            Direction = WaveDirection.Left,
            Brightness = 100
        },
        new KeyboardProfile
        {
            Name = "Profile 3",
            Mode = LightingMode.Customize,
            UseRainbow = false,
            SteadyColorHex = "#00D4FF",
            ZoneColorsHex = ["#FF1E42", "#FF8C00", "#00E5A0", "#0099FF"],
            Speed = LightSpeed.Medium,
            Direction = WaveDirection.Right,
            Brightness = 100
        }
    ];
}

public static class ProfileStore
{
    private static readonly string StorePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "KatanaRGB",
        "profiles.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(StorePath))
            {
                string json = File.ReadAllText(StorePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is { Profiles.Length: 3 })
                {
                    foreach (var p in loaded.Profiles)
                    {
                        if (p.ZoneColorsHex is not { Length: 4 })
                            p.ZoneColorsHex = ["#E5253F", "#FF5500", "#00C2FF", "#9B30FF"];
                    }
                    loaded.ActiveProfileIndex = Math.Clamp(loaded.ActiveProfileIndex, 0, 2);
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults on corrupted file
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        string? dir = Path.GetDirectoryName(StorePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(StorePath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
