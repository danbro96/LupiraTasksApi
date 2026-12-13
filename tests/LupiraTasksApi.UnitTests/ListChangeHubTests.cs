using LupiraTasksApi.Core.Application.Lists;
using Xunit;

namespace LupiraTasksApi.UnitTests;

public sealed class ListChangeHubTests
{
    private readonly ListChangeHub _hub = new();

    [Fact]
    public void A_burst_of_changes_reads_as_one_signal()
    {
        var listId = Guid.CreateVersion7();
        using var subscription = _hub.Subscribe(listId);

        _hub.Publish([listId]);
        _hub.Publish([listId]);

        Assert.True(subscription.Changes.TryRead(out _));
        Assert.False(subscription.Changes.TryRead(out _));
    }

    [Fact]
    public void Every_subscriber_of_the_list_and_no_other_is_signalled()
    {
        var listId = Guid.CreateVersion7();
        using var first = _hub.Subscribe(listId);
        using var second = _hub.Subscribe(listId);
        using var other = _hub.Subscribe(Guid.CreateVersion7());

        _hub.Publish([listId]);

        Assert.True(first.Changes.TryRead(out _));
        Assert.True(second.Changes.TryRead(out _));
        Assert.False(other.Changes.TryRead(out _));
    }

    [Fact]
    public void A_disposed_subscription_is_not_signalled()
    {
        var listId = Guid.CreateVersion7();
        var subscription = _hub.Subscribe(listId);
        using var remaining = _hub.Subscribe(listId);

        subscription.Dispose();
        _hub.Publish([listId]);

        Assert.False(subscription.Changes.TryRead(out _));
        Assert.True(remaining.Changes.TryRead(out _));
    }
}
