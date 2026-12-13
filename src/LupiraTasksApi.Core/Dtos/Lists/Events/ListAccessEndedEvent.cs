namespace LupiraTasksApi.Core.Dtos.Lists.Events;

/// <summary>The caller can no longer read the list (removed, link revoked or expired, list deleted); the stream ends.</summary>
public sealed class ListAccessEndedEvent : ListStreamEvent
{
    public const string Name = "accessEnded";
}
