namespace LupiraTasksApi.Core.Dtos.Lists.Events;

/// <summary>The list or one of its items or share links changed; refetch it.</summary>
public sealed class ListChangedEvent : ListStreamEvent
{
    public const string Name = "changed";

    public required Guid ListId { get; set; }
}
