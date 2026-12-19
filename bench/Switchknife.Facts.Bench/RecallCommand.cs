using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;

namespace Switchknife.Facts.Bench;

/// <summary>
/// <c>recall</c>: loads a memory bank's texts into one Facts namespace (one episode and one fact per memory) and scores
/// <see cref="FactsStore.SearchAsync"/> on a questions fixture the way bin/hindsight_recall_check.py scores Hindsight: a
/// question passes when every expected keyword appears in one of the top 3 hits. Text search, plus the vector list when an embedder is given (<c>--embeddings-url</c>).
/// </summary>
internal static class RecallCommand
{
    private const int TopHits = 3;

    /// <summary>A piece longer than 300 characters (a URL, a blob) is cut at 300, so no fact breaks the store's length check.</summary>
    private static IEnumerable<string> HardCut(string part) => part.Length <= 300 ? [part] : part.Chunk(300).Select(c => new string(c));

    /// <summary>A fact's text is at most 300 characters: a longer memory is cut at sentence ends, then at spaces, into facts of that size.</summary>
    internal static List<string> Chunks(string text)
    {
        var result = new List<string>();
        var current = "";
        foreach (var part in Regex.Split(text.Trim(), @"(?<=[.!?])\s+").SelectMany(sentence => sentence.Length <= 300 ? [sentence] : Regex.Split(sentence, @"\s+")).SelectMany(HardCut))
        {
            var joined = current.Length == 0 ? part : current + " " + part;
            if (joined.Length <= 300)
            {
                current = joined;
                continue;
            }

            if (current.Length > 0)
            {
                result.Add(current);
            }

            current = part;
        }

        if (current.Length > 0)
        {
            result.Add(current);
        }

        return result;
    }

    /// <param name="banks">Bank name and dump file pairs (<c>world=world.json</c>); each bank becomes its own namespace, and a question is searched in the namespace of its "bank".</param>
    public static async Task<int> RunAsync(string connection, IReadOnlyDictionary<string, string> banks, string fixtureFile, bool fresh, bool json, int? minimum, IRecallEmbedder? embedder = null)
    {
        await using var data = NpgsqlDataSource.Create(connection);
        await using (var schema = data.CreateCommand(fresh ? "drop schema if exists facts cascade" : "select 1"))
        {
            await schema.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        await using (var create = data.CreateCommand(FactsSchema.Sql))
        {
            await create.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        var stores = new Dictionary<string, FactsStore>();
        var summary = new List<string>();
        foreach (var (name, file) in banks)
        {
            var store = new FactsStore(data, name);
            stores[name] = store;
            var (loaded, pieces) = await LoadAsync(store, name, file).ConfigureAwait(false);
            if (embedder is not null)
            {
                await EmbedFactsAsync(data, store, name, embedder).ConfigureAwait(false);
            }

            summary.Add($"{name}: {loaded} memories as {pieces} facts");
        }

        using var fixture = JsonDocument.Parse(await File.ReadAllTextAsync(fixtureFile).ConfigureAwait(false));
        var rows = new List<(string Question, int Rank)>();
        foreach (var item in fixture.RootElement.EnumerateArray())
        {
            var question = item.GetProperty("q").GetString()!;
            var expected = item.GetProperty("expect").EnumerateArray().Select(e => e.GetString()!).ToList();
            var store = stores[item.GetProperty("bank").GetString()!];
            var hits = await AskAsync((text, vector, model, limit) => store.SearchAsync(text, vector, model, limit), question, embedder).ConfigureAwait(false);
            var rank = 0;
            for (var i = 0; i < Math.Min(TopHits, hits.Count) && rank == 0; i++)
            {
                if (expected.All(k => Regex.IsMatch(hits[i].Fact.Text, Regex.Escape(k), RegexOptions.IgnoreCase | RegexOptions.Singleline)))
                {
                    rank = i + 1;
                }
            }

            rows.Add((question, rank));
        }

        var ok = rows.Count(r => r.Rank > 0);
        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(rows.Select(r => new { question = r.Question, rank = r.Rank, pass = r.Rank > 0 })));
        }
        else
        {
            foreach (var r in rows)
            {
                Console.WriteLine($"{(r.Rank > 0 ? "PASS" : "FAIL")} {r.Rank} {r.Question}");
            }
        }

        Console.WriteLine($"facts-recall-check: {ok}/{rows.Count} in top {TopHits} ({string.Join("; ", summary)})");
        return ok >= (minimum ?? rows.Count) ? 0 : 1;
    }

    /// <summary>Searches for a question: its text always, and its embedding as the vector list when an embedder is given (the two lists fuse inside <see cref="FactsStore.SearchAsync"/>).</summary>
    internal static async Task<IReadOnlyList<SearchHit>> AskAsync(
        Func<string, ReadOnlyMemory<float>, string?, int, Task<IReadOnlyList<SearchHit>>> search, string question, IRecallEmbedder? embedder)
    {
        if (embedder is null)
        {
            return await search(question, ReadOnlyMemory<float>.Empty, null, TopHits).ConfigureAwait(false);
        }

        var vector = (await embedder.EmbedAsync([question]).ConfigureAwait(false))[0];
        return await search(question, vector, embedder.Model, TopHits).ConfigureAwait(false);
    }

    private static async Task EmbedFactsAsync(NpgsqlDataSource data, FactsStore store, string ns, IRecallEmbedder embedder)
    {
        var ids = new List<Guid>();
        var texts = new List<string>();
        await using (var command = data.CreateCommand("select id, text from facts.facts where namespace = $1 and retired_at is null"))
        {
            command.Parameters.AddWithValue(ns);
            await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                ids.Add(reader.GetGuid(0));
                texts.Add(reader.GetString(1));
            }
        }

        var vectors = await embedder.EmbedAsync(texts).ConfigureAwait(false);
        await store.SetEmbeddingsAsync(embedder.Model, ids.Select((id, i) => new FactEmbedding(id, vectors[i])).ToList()).ConfigureAwait(false);
    }

    private static async Task<(int Loaded, int Pieces)> LoadAsync(FactsStore store, string ns, string file)
    {
        await store.DefinePredicateAsync("note", Cardinality.Many).ConfigureAwait(false);
        var subject = await store.EnsureEntityAsync("bank", ns, "bank:" + ns).ConfigureAwait(false);
        using var bank = JsonDocument.Parse(await File.ReadAllTextAsync(file).ConfigureAwait(false));
        var loaded = 0;
        var pieces = 0;
        foreach (var item in bank.RootElement.EnumerateArray())
        {
            var id = item.GetProperty("id").GetString()!;
            var text = item.GetProperty("text").GetString()!;
            var from = item.TryGetProperty("date", out var d) && d.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(d.GetString(), CultureInfo.InvariantCulture, out var parsed)
                ? parsed : DateTimeOffset.UnixEpoch;
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
            var chunks = Chunks(text);
            await store.IngestAsync(new NewEpisode("memory", id, hash, from), chunks.Select((c, i) => new NewFact(subject, "note", chunks.Count == 1 ? id : $"{id}#{i}", from, Text: c)).ToList()).ConfigureAwait(false);
            loaded++;
            pieces += chunks.Count;
        }

        return (loaded, pieces);
    }
}
