using System.Runtime.CompilerServices;
using LupiraTasksApi.Core.Application.Shares;
using LupiraTasksApi.Core.Auth;
using LupiraTasksApi.Core.Domain;
using LupiraTasksApi.Core.Domain.Shares;
using LupiraTasksApi.Core.Dtos.Lists.Events;
using Marten;
using Microsoft.Extensions.Options;

namespace LupiraTasksApi.Core.Application.Lists;

/// <summary>
/// Live list streams: a <see cref="ListChangedEvent"/> after each commit that touches the list, while the caller can
/// still read it. Access is re-checked on every change, so removal, revocation and deletion end the stream with a
/// <see cref="ListAccessEndedEvent"/>. A stream method returns null (not found) when the caller can't read the list.
/// </summary>
public sealed class ListStreamService
{
    private readonly IDocumentStore _store;
    private readonly ListChangeHub _hub;
    private readonly ListStreamOptions _options;

    public ListStreamService(IDocumentStore store, ListChangeHub hub, IOptions<ListStreamOptions> options)
    {
        _store = store;
        _hub = hub;
        _options = options.Value;
    }

    public Task<IAsyncEnumerable<ListStreamEvent>?> StreamForMemberAsync(Caller caller, Guid listId, CancellationToken ct)
    {
        var principalId = caller.PrincipalId!.Value;
        return OpenAsync(listId, token => MemberCanReadAsync(listId, principalId, token), ct);
    }

    public Task<IAsyncEnumerable<ListStreamEvent>?> StreamForShareAsync(ShareGrant grant, CancellationToken ct) =>
        OpenAsync(grant.ListId, token => ShareCanReadAsync(grant, token), ct);

    private async Task<IAsyncEnumerable<ListStreamEvent>?> OpenAsync(
        Guid listId, Func<CancellationToken, Task<bool>> canRead, CancellationToken ct)
    {
        // Subscribe before the check so a change or revocation between the two isn't missed.
        var subscription = _hub.Subscribe(listId);
        if (await canRead(ct))
        {
            return EventsAsync(listId, subscription, canRead, ct);
        }

        subscription.Dispose();
        return null;
    }

    private async IAsyncEnumerable<ListStreamEvent> EventsAsync(
        Guid listId,
        ListChangeSubscription subscription,
        Func<CancellationToken, Task<bool>> canRead,
        [EnumeratorCancellation] CancellationToken ct)
    {
        using var lease = subscription;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(ct);
        lifetime.CancelAfter(_options.MaxLifetime);
        using var heartbeat = new PeriodicTimer(_options.HeartbeatInterval);

        // Opens the response at once, so the client knows it is live before the first change.
        yield return new ListHeartbeatEvent();
        var changed = subscription.Changes.WaitToReadAsync(lifetime.Token).AsTask();
        var beat = heartbeat.WaitForNextTickAsync(lifetime.Token).AsTask();
        while (true)
        {
            var next = await Task.WhenAny(changed, beat);
            if (next.IsCanceled)
            {
                yield break;
            }

            if (next == beat)
            {
                yield return new ListHeartbeatEvent();
                beat = heartbeat.WaitForNextTickAsync(lifetime.Token).AsTask();
                continue;
            }

            subscription.Changes.TryRead(out _);
            if (!await canRead(ct))
            {
                yield return new ListAccessEndedEvent();
                yield break;
            }

            yield return new ListChangedEvent { ListId = listId };
            changed = subscription.Changes.WaitToReadAsync(lifetime.Token).AsTask();
        }
    }

    private async Task<bool> MemberCanReadAsync(Guid listId, Guid principalId, CancellationToken ct)
    {
        await using var session = _store.LightweightSession();
        return (await new AccessResolver(session).RequireMembershipAsync(listId, principalId, ListRole.Viewer, ct)).Allowed;
    }

    private async Task<bool> ShareCanReadAsync(ShareGrant grant, CancellationToken ct)
    {
        await using var session = _store.LightweightSession();
        var link = await session.LoadAsync<ShareLink>(grant.ShareId, ct);
        return link is not null
            && link.IsActive(DateTimeOffset.UtcNow)
            && (await new AccessResolver(session).AuthorizeAsync(Caller.ForShare(grant), grant.ListId, ListRole.Viewer, ct)).Allowed;
    }
}
