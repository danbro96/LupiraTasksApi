using System.Threading.Channels;

namespace LupiraTasksApi.Core.Application.Lists;

/// <summary>One open stream's view of <see cref="ListChangeHub"/>; a burst of changes reads as one signal.</summary>
public sealed class ListChangeSubscription : IDisposable
{
    private readonly Action _unsubscribe;

    internal ListChangeSubscription(ChannelReader<bool> changes, Action unsubscribe)
    {
        Changes = changes;
        _unsubscribe = unsubscribe;
    }

    public ChannelReader<bool> Changes { get; }

    public void Dispose() => _unsubscribe();
}
