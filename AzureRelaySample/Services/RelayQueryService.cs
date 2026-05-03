using System.Text;
using Microsoft.Azure.Relay;

namespace AzureRelaySample.Services;

public class RelayQueryService(IConfiguration config)
{
    private readonly string _relayNamespace = config["RelayNamespace"]!;
    private readonly string _connectionName = config["ConnectionName"]!;
    private readonly string _keyName = config["KeyName"]!;
    private readonly string _key = config["Key"]!;

    public async Task<string> QueryAsync(string sql)
    {
        
        var tokenProvider = TokenProvider.CreateSharedAccessSignatureTokenProvider(
            _keyName, _key);
        var uri = new Uri($"https://{_relayNamespace}/{_connectionName}");
        var token = (await tokenProvider.GetTokenAsync(uri.AbsoluteUri, TimeSpan.FromHours(1))).TokenString;
        var client = new HttpClient();
        var request = new HttpRequestMessage
        {
            RequestUri = uri,
            Method = HttpMethod.Post,
            Content = new StringContent(sql, Encoding.UTF8, "application/text")
        };
        request.Headers.Add("ServiceBusAuthorization", token);
        var response = await client.SendAsync(request);

        return await response.Content.ReadAsStringAsync();
    }

    // Helper: parse SAS connection string fields
    private static string GetEndpoint(string cs) =>
        Parse(cs, "Endpoint").Replace("sb://", "").TrimEnd('/');
    private static string GetKeyName(string cs)  => Parse(cs, "SharedAccessKeyName");
    private static string GetKeyValue(string cs) => Parse(cs, "SharedAccessKey");

    private static string Parse(string cs, string key) =>
        cs.Split(';')
            .First(p => p.StartsWith(key))
            .Split('=', 2)[1];
}