using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace APPA.Domain
{
    public class EmbeddingEngine
    {
        private readonly HttpClient _http = new();

        public async Task<float[]> Embed(string text)
        {
            var body = new
            {
                model = "nomic-embed-text",
                prompt = text
            };

            var json = JsonSerializer.Serialize(body);

            var response = await _http.PostAsync(
                "http://localhost:11434/api/embeddings",
                new StringContent(json, Encoding.UTF8, "application/json")
            );

            var content = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(content);

            return doc.RootElement
                .GetProperty("embedding")
                .EnumerateArray()
                .Select(x => x.GetSingle())
                .ToArray();
        }
    }
}
