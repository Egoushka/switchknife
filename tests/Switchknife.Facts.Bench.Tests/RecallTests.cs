using System.Text.Json;
using Switchknife.Facts.Bench;

namespace Switchknife.Facts.Bench.Tests;

public sealed class RecallTests
{
    private sealed class FakeEmbedder : IRecallEmbedder
    {
        public string Model => "fake";

        public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<float[]>>(texts.Select(_ => new float[] { 1, 0, 0 }).ToList());
    }

    [Fact]
    public async Task A_question_searches_with_its_embedding_as_the_vector_list_when_an_embedder_is_given()
    {
        ReadOnlyMemory<float> seenVector = default;
        string? seenModel = null;
        Task<IReadOnlyList<SearchHit>> Search(string text, ReadOnlyMemory<float> vector, string? model, int limit)
        {
            seenVector = vector;
            seenModel = model;
            return Task.FromResult<IReadOnlyList<SearchHit>>([]);
        }

        await RecallCommand.AskAsync(Search, "why no minio?", new FakeEmbedder());

        Assert.Equal([1f, 0f, 0f], seenVector.ToArray());
        Assert.Equal("fake", seenModel);
    }

    [Fact]
    public async Task Without_an_embedder_a_question_is_text_only()
    {
        ReadOnlyMemory<float> seenVector = new float[] { 9 };
        string? seenModel = "x";
        Task<IReadOnlyList<SearchHit>> Search(string text, ReadOnlyMemory<float> vector, string? model, int limit)
        {
            seenVector = vector;
            seenModel = model;
            return Task.FromResult<IReadOnlyList<SearchHit>>([]);
        }

        await RecallCommand.AskAsync(Search, "why no minio?", null);

        Assert.True(seenVector.IsEmpty);
        Assert.Null(seenModel);
    }

    [Fact]
    public void An_embeddings_response_is_read_in_index_order()
    {
        using var body = JsonDocument.Parse("""{"data":[{"index":1,"embedding":[0,1]},{"index":0,"embedding":[1,0]}]}""");

        var vectors = HttpRecallEmbedder.Parse(body.RootElement);

        Assert.Equal([1f, 0f], vectors[0]);
        Assert.Equal([0f, 1f], vectors[1]);
    }

    [Fact]
    public void A_piece_longer_than_a_fact_is_cut_so_no_text_passes_300_characters()
    {
        var chunks = RecallCommand.Chunks(new string('x', 650) + ". short tail");

        Assert.All(chunks, c => Assert.True(c.Length <= 300));
        Assert.True(chunks.Count >= 3);
    }
}
