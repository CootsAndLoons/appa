using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Net.Http.Json;
using OllamaSharp;

namespace APPA.Pages;

public class IndexModel : PageModel
{
    [BindProperty]
    public string Query { get; set; }
    public string? Result { get; set; }
    public void OnGet()
    {

    }
    public async Task<IActionResult> OnPost()
    {
        var uri = new Uri("http://localhost:11434");

        var client = new OllamaApiClient(uri);

        client.SelectedModel = "llama3.2";

        var result = await client.GenerateAsync(Query).StreamToEndAsync();

        Result = result.Response;

        return Page();
    }


}
