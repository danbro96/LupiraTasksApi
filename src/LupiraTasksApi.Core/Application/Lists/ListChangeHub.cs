using System.Threading.Channels;

namespace LupiraTasksApi.Core.Application.Lists;

/// <summary>
/// In-process fan-out of committed list changes to open list streams. One container serves REST, MCP, DAV and
/// share-link writes, so every commit passes through here.
/// </summary>
public sealed class ListChangeHub
{
    private readonly Dictionary<Guid, List<Channel<bool>>> _subscribers = [];
    private readonly Lock _gate = new();

    public ListChangeSubscription Subscribe(Guid listId)
    {
        var channel = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });
        lock (_gate)
        {
            if (!_subscribers.TryGetValue(listId, out var channels))
            {
                _subscribers[listId] = channels = [];
            }

            channels.Add(channel);
        }

        return new ListChangeSubscription(channel.Reader, () => Unsubscribe(listId, channel));
    }

    public void Publish(IEnumerable<Guid> listIds)
    {
        lock (_gate)
        {
            foreach (var listId in listIds)
            {
                if (_subscribers.TryGetValue(listId, out var channels))
                {
                    foreach (var channel in channels)
                    {
                        channel.Writer.TryWrite(true);
                    }
                }
            }
        }
    }

    private void Unsubscribe(Guid listId, Channel<bool> channel)
    {
        lock (_gate)
        {
            if (_subscribers.TryGetValue(listId, out var channels) && channels.Remove(channel) && channels.Count == 0)
            {
                _subscribers.Remove(listId);
            }
        }
    }
}
