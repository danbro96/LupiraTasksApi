using System.Text.Json.Serialization;

namespace LupiraTasksApi.Core.Dtos.Lists.Events;

/// <summary>A frame of a live list stream; <c>type</c>, also the event name, names the variant.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ListChangedEvent), ListChangedEvent.Name)]
[JsonDerivedType(typeof(ListAccessEndedEvent), ListAccessEndedEvent.Name)]
[JsonDerivedType(typeof(ListHeartbeatEvent), ListHeartbeatEvent.Name)]
public abstract class ListStreamEvent
{
}
