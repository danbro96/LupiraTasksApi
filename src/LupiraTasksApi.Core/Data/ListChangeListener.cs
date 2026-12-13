using LupiraTasksApi.Core.Application.Lists;
using LupiraTasksApi.Core.Domain.Items;
using LupiraTasksApi.Core.Domain.Lists;
using LupiraTasksApi.Core.Domain.Shares;
using Marten;
using Marten.Services;

namespace LupiraTasksApi.Core.Data;

/// <summary>
/// Publishes the lists a commit touched, read off the inline snapshots it wrote. An item never changes list, and
/// deletes are soft, so inserted and updated snapshots cover every change.
/// </summary>
public sealed class ListChangeListener : DocumentSessionListenerBase
{
    private readonly ListChangeHub _hub;

    public ListChangeListener(ListChangeHub hub)
    {
        _hub = hub;
    }

    public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token)
    {
        _hub.Publish(ListIdsOf(commit.Inserted.Concat(commit.Updated)));
        return Task.CompletedTask;
    }

    internal static IReadOnlySet<Guid> ListIdsOf(IEnumerable<object> documents) =>
        documents
            .Select(document => document switch
            {
                Item item => item.ListId,
                TodoList list => list.Id,
                ShareLink link => link.ListId,
                _ => (Guid?) null,
            })
            .OfType<Guid>()
            .ToHashSet();
}
