using System.Text.Json.Serialization;

namespace NasControl.Models;

/// <summary>One station as stored in config.json.</summary>
public sealed class NasStation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 5001;
    public bool UseHttps { get; set; } = true;
    public string Mac { get; set; } = "";
    public string BroadcastAddress { get; set; } = "255.255.255.255";
    public string UserName { get; set; } = "";

    /// <summary>Password encrypted with DPAPI (CurrentUser), Base64. Never plain text.</summary>
    public string ProtectedPassword { get; set; } = "";

    /// <summary>Drive bays of the NAS icon on the card: 1, 2, 4, 5, 6, 8 or 12; anything else = 2.</summary>
    public int IconBays { get; set; } = 2;

    /// <summary>File name of the picture shown instead of the icon (see PictureStore); null = the icon.</summary>
    public string? Picture { get; set; }

    [JsonIgnore]
    public bool HasPassword => !string.IsNullOrEmpty(ProtectedPassword);

    public NasStation Clone() => (NasStation)MemberwiseClone();
}

public sealed class AppConfig
{
    public int Version { get; set; } = 1;

    /// <summary>"cs" or "en"; null = follow the Windows UI language.</summary>
    public string? Language { get; set; }

    /// <summary>"light" or "dark"; null = follow the Windows app mode.</summary>
    public string? Theme { get; set; }

    public bool ConfirmWake { get; set; } = true;
    public bool ConfirmShutdown { get; set; } = true;

    public List<NasStation> Stations { get; set; } = new();
}
