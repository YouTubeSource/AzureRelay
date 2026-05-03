// On-premises Hybrid Connection Listener
// Bridges Azure Relay ↔ SQL Server

using System.Net;
using Microsoft.Azure.Relay;
using System.Text.Json;
using Microsoft.Data.SqlClient;

const string relayNamespace = "{RelayNamespace}.servicebus.windows.net";
const string connectionName = "{HybridConnectionName}";
const string keyName = "{SASKeyName}";
const string key = "{SASKey}";
const string sqlConnectionString = "{SqlConnectionString}";

var tokenProvider = TokenProvider.CreateSharedAccessSignatureTokenProvider(keyName, key);
var listener = new HybridConnectionListener(new Uri($"sb://{relayNamespace}/{connectionName}"), tokenProvider);

// Subscribe to the status events.
listener.Connecting += (o, e) => { Console.WriteLine("Connecting"); };
listener.Offline += (o, e) => { Console.WriteLine("Offline"); };
listener.Online += (o, e) => { Console.WriteLine("Online"); };

// Provide an HTTP request handler
listener.RequestHandler = (context) =>
{
    // Do something with context.Request.Url, HttpMethod, Headers, InputStream...
    
    // read the query from the request body
    var query = new StreamReader(context.Request.InputStream).ReadToEnd();
    Console.WriteLine($"Query received: {query}");
    
    try
    {
        using var sql = new SqlConnection(sqlConnectionString);
        sql.Open();

        using var cmd = new SqlCommand(query, sql);
        using var dr  = cmd.ExecuteReader();

        var rows = new List<Dictionary<string, object?>>();
        while (dr.Read())
        {
            var row = new Dictionary<string, object?>();
            for (int i = 0; i < dr.FieldCount; i++)
                row[dr.GetName(i)] = dr.IsDBNull(i) ? null : dr.GetValue(i);
            rows.Add(row);
        }

        context.Response.StatusCode = HttpStatusCode.OK;
        context.Response.StatusDescription = "OK";
        using var sw = new StreamWriter(context.Response.OutputStream);
        sw.WriteLine(JsonSerializer.Serialize(rows));
    }
    catch (Exception ex)
    {
        using var sw = new StreamWriter(context.Response.OutputStream);
        sw.WriteLine($"ERROR: {ex.Message}");
    }
    
    context.Response.Close();
};

await listener.OpenAsync();
Console.WriteLine("Server listening");

await Console.In.ReadLineAsync();

await listener.CloseAsync();
