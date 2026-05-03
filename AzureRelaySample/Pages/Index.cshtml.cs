using AzureRelaySample.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureRelaySample.Pages;

public class IndexModel(RelayQueryService relay) : PageModel
{
    public string ResultJson { get; set; } = "[]";
    
    public void OnGet()
    {
    }
    
    public async Task OnPostAsync(string query)
    {
        // ⚠ Validate / allowlist queries in production!
        ResultJson = await relay.QueryAsync(query);
    }
}