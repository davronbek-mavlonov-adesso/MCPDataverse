using Microsoft.PowerPlatform.Dataverse.Client;

namespace DataverseSchemaMcp.Services;

/// <summary>Lazy, shared ServiceClient. Signs in (OAuth) on first tool call, not at startup.</summary>
public sealed class DataverseClientProvider
{
    private const string AppId = "51f81489-12ee-4a9e-aaae-a2591f45987d";
    private readonly Lazy<ServiceClient> _client = new(Create, LazyThreadSafetyMode.ExecutionAndPublication);

    public ServiceClient Client => _client.Value;

    private static ServiceClient Create()
    {
        var url = Environment.GetEnvironmentVariable("DATAVERSE_ORG_URL")?.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(url))
            throw new InvalidOperationException("DATAVERSE_ORG_URL is not set (e.g. https://yourorg.crm.dynamics.com).");

        var cs = $"AuthType=OAuth;Url={url};AppId={AppId};RedirectUri=http://localhost;LoginPrompt=Auto";
        var client = new ServiceClient(cs);
        if (!client.IsReady)
            throw new InvalidOperationException($"Dataverse connection failed: {client.LastError}");
        return client;
    }
}
