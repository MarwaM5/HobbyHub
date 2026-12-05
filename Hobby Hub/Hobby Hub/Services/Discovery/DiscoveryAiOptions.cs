namespace Hobby_Hub.Services.Discovery;

public class DiscoveryAiOptions
{
    public DiscoveryProviderOptions Primary { get; set; } = new();
    public DiscoveryProviderOptions Backup { get; set; } = new();
}

public class DiscoveryProviderOptions
{
    public string Endpoint { get; set; } = "";
    public string Model { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string? ReasoningEffort { get; set; }
    public bool UseJsonObjectMode { get; set; }
}
