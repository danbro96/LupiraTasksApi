using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Lupira.Testing.Postgres;
using LupiraTasksApi.Core.Domain;
using LupiraTasksApi.Core.Dtos.Items;
using LupiraTasksApi.Core.Dtos.Lists;
using Xunit;

namespace LupiraTasksApi.IntegrationTests;

/// <summary>Live list streams over HTTP: change frames from another writer, and the stream ending when access does.</summary>
public sealed class ListStreamTests(TasksApiTestFactory factory) : IntegrationTest(factory)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task A_member_sees_another_members_change()
    {
        var alice = Factory.ApiClient("alice@x.test");
        var bob = Factory.ApiClient("bob@x.test");
        var list = await CreateListAsync(alice);
        await AddMemberAsync(alice, list.Id, "bob@x.test");
        var item = await CreateItemAsync(alice, list.Id);

        await using var stream = await OpenAsync(bob, $"/lists/{list.Id}/events");
        (await SendJson(alice, HttpMethod.Patch, $"/lists/{list.Id}/items/{item.Id}",
            new UpdateItemRequest { Title = "Oat milk", TitleProvided = true })).EnsureSuccessStatusCode();

        var frame = await stream.NextAsync();
        Assert.Equal("changed", frame.GetProperty("type").GetString());
        Assert.Equal(list.Id, frame.GetProperty("listId").GetGuid());
    }

    [Fact]
    public async Task A_removed_member_gets_access_ended_and_the_stream_closes()
    {
        var alice = Factory.ApiClient("alice@x.test");
        var bob = Factory.ApiClient("bob@x.test");
        var list = await CreateListAsync(alice);
        var bobId = (await AddMemberAsync(alice, list.Id, "bob@x.test")).Members.Single(m => m.Email == "bob@x.test").PrincipalId;

        await using var stream = await OpenAsync(bob, $"/lists/{list.Id}/events");
        (await SendJson(alice, HttpMethod.Delete, $"/lists/{list.Id}/members/{bobId}")).EnsureSuccessStatusCode();

        Assert.Equal("accessEnded", (await stream.NextAsync()).GetProperty("type").GetString());
        Assert.False(await stream.MoreAsync());
    }

    [Fact]
    public async Task A_revoked_share_link_gets_access_ended()
    {
        var alice = Factory.ApiClient("alice@x.test");
        var list = await CreateListAsync(alice);
        var link = await MintShareLinkAsync(alice, list.Id, ShareAccess.Read);

        await using var stream = await OpenAsync(Factory.CreateClient(), $"/shared/{link.Token}/events");
        (await SendJson(alice, HttpMethod.Delete, $"/lists/{list.Id}/shares/{link.ShareId}")).EnsureSuccessStatusCode();

        Assert.Equal("accessEnded", (await stream.NextAsync()).GetProperty("type").GetString());
        Assert.False(await stream.MoreAsync());
    }

    [Fact]
    public async Task A_non_member_gets_404()
    {
        var alice = Factory.ApiClient("alice@x.test");
        var list = await CreateListAsync(alice);

        var resp = await Factory.ApiClient("carol@x.test").GetAsync($"/lists/{list.Id}/events");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Heartbeats_keep_an_idle_stream_open()
    {
        var alice = Factory.ApiClient("alice@x.test");
        var list = await CreateListAsync(alice);

        await using var stream = await OpenAsync(alice, $"/lists/{list.Id}/events");

        Assert.Equal("heartbeat", (await stream.NextAsync(includeHeartbeats: true)).GetProperty("type").GetString());
    }

    [Fact]
    public async Task OpenApi_documents_the_streams_as_server_sent_events()
    {
        using var doc = JsonDocument.Parse(await Factory.CreateClient().GetStringAsync("/openapi/v1.json"));
        var paths = doc.RootElement.GetProperty("paths");

        foreach (var path in new[] { "/lists/{listId}/events", "/shared/{token}/events" })
        {
            var ok = paths.GetProperty(path).GetProperty("get").GetProperty("responses").GetProperty("200");
            Assert.True(ok.GetProperty("content").TryGetProperty("text/event-stream", out _), path);
        }
    }

    private static async Task<ListDto> AddMemberAsync(HttpClient owner, Guid listId, string email)
    {
        var resp = await SendJson(owner, HttpMethod.Post, $"/lists/{listId}/members", new AddMemberRequest { Email = email });
        resp.EnsureSuccessStatusCode();
        return await ReadAsync<ListDto>(resp);
    }

    /// <summary>Opens a stream and consumes its opening heartbeat, so the subscription is known to be live.</summary>
    private static async Task<OpenStream> OpenAsync(HttpClient client, string path)
    {
        var timeout = new CancellationTokenSource(Patience);
        var resp = await client.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        resp.EnsureSuccessStatusCode();
        Assert.Equal("text/event-stream", resp.Content.Headers.ContentType?.MediaType);
        var frames = SseParser.Create(await resp.Content.ReadAsStreamAsync(timeout.Token))
            .EnumerateAsync(timeout.Token)
            .GetAsyncEnumerator(timeout.Token);
        var stream = new OpenStream(resp, frames, timeout);
        Assert.Equal("heartbeat", (await stream.NextAsync(includeHeartbeats: true)).GetProperty("type").GetString());
        return stream;
    }

    private sealed class OpenStream(HttpResponseMessage response, IAsyncEnumerator<SseItem<string>> frames, CancellationTokenSource timeout)
        : IAsyncDisposable
    {
        public async Task<JsonElement> NextAsync(bool includeHeartbeats = false)
        {
            while (await frames.MoveNextAsync())
            {
                var data = JsonDocument.Parse(frames.Current.Data).RootElement;
                Assert.Equal(data.GetProperty("type").GetString(), frames.Current.EventType);
                if (includeHeartbeats || data.GetProperty("type").GetString() != "heartbeat") return data;
            }

            throw new InvalidOperationException("The stream ended.");
        }

        public async Task<bool> MoreAsync() => await frames.MoveNextAsync();

        public async ValueTask DisposeAsync()
        {
            await timeout.CancelAsync();
            await frames.DisposeAsync();
            response.Dispose();
            timeout.Dispose();
        }
    }
}
