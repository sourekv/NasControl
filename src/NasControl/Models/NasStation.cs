using System.Text.Json.Serialization;

namespace NasControl.Models;

/// <summary>One Synology NAS as stored in config.json.</summary>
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

    [JsonIgnore]
    public bool HasPassword => !string.IsNullOrEmpty(ProtectedPassword);

    [JsonIgnore]
    public string DsmUrl
    {
        get
        {
            var host = Host.Contains(':') && !Host.StartsWith('[') ? $"[{Host}]" : Host;
            return $"{(UseHttps ? "https" : "http")}://{host}:{Port}/";
        }
    }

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

    /// <summary>Optional list columns that are hidden: "address", "mac", "user".</summary>
    public List<string> HiddenColumns { get; set; } = new() { "user" };

    public List<NasStation> Stations { get; set; } = new();
}
