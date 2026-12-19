using System.Net.Http.Json;
using System.Text.Json;

namespace Switchknife.Facts.Bench;

/// <summary>Turns texts into embedding vectors for the recall command: the vector list of Facts search needs a vector for every fact and for every question.</summary>
internal interface IRecallEmbedder
{
    /// <summary>The model name the vectors are stored and searched under.</summary>
    string Model { get; }

    /// <summary>One vector per text, in the order given.</summary>
    Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}

/// <summary>An OpenAI-compatible <c>POST {base}/embeddings</c> endpoint (the homelab's nytka-embeddings TEI serves one, free and on the tailnet).</summary>
internal sealed class HttpRecallEmbedder(HttpClient http, string baseUrl, string model, int batch = 16) : IRecallEmbedder
{
    public string Model { get; } = model;

    public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        var result = new List<float[]>(texts.Count);
        foreach (var chunk in texts.Chunk(batch))
        {
            using var response = await http.PostAsJsonAsync(baseUrl.TrimEnd('/') + "/embeddings", new { model = Model, input = chunk }, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            var vectors = Parse(body.RootElement);
            if (vectors.Count != chunk.Length)
            {
                throw new InvalidOperationException($"The embedding endpoint returned {vectors.Count} vectors for {chunk.Length} texts.");
            }

            result.AddRange(vectors);
        }

        return result;
    }

    /// <summary>The <c>data[].embedding</c> arrays of an OpenAI-style response, ordered by <c>index</c>.</summary>
    internal static List<float[]> Parse(JsonElement root) =>
        root.GetProperty("data").EnumerateArray()
            .OrderBy(d => d.TryGetProperty("index", out var i) ? i.GetInt32() : 0)
            .Select(d => d.GetProperty("embedding").EnumerateArray().Select(x => x.GetSingle()).ToArray())
            .ToList();
}
