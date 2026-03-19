using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http;
using System.Net.Http.Json;
using OllamaSharp;

namespace APPA.Pages;

public class IndexModel : PageModel
{
    private readonly HttpClient _httpClient;

    public IndexModel(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient("api");
    }

    [BindProperty]
    public string Query { get; set; }
    public string? Result { get; set; }
    public void OnGet()
    {

    }
    public async Task<IActionResult> OnPost()
    {
        var response = await _httpClient.PostAsJsonAsync("/", new { Message = Query });

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ChatReply>();
            Result = result?.Reply;
        }

        return Page();
    }


}
record ChatReply(string Reply);
