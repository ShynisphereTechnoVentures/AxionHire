namespace AxiHire.Infrastructure.Options;

public sealed class AiPlatformOptions
{
    public bool Enabled { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public int SnapshotTtlMinutes { get; set; } = 360;
}
