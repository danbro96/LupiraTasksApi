namespace LupiraTasksApi.Core.Dtos.Lists.Events;

/// <summary>Keeps idle proxies from closing the stream.</summary>
public sealed class ListHeartbeatEvent : ListStreamEvent
{
    public const string Name = "heartbeat";
}
