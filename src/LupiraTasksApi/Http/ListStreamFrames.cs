using System.Net.ServerSentEvents;
using LupiraTasksApi.Core.Dtos.Lists.Events;

namespace LupiraTasksApi.Http;

/// <summary>Sends each list stream event under its <c>type</c> as the event name.</summary>
public static class ListStreamFrames
{
    public static IAsyncEnumerable<SseItem<ListStreamEvent>> Of(IAsyncEnumerable<ListStreamEvent> events) =>
        events.Select(e => new SseItem<ListStreamEvent>(e, e switch
        {
            ListChangedEvent => ListChangedEvent.Name,
            ListAccessEndedEvent => ListAccessEndedEvent.Name,
            ListHeartbeatEvent => ListHeartbeatEvent.Name,
            _ => throw new ArgumentOutOfRangeException(nameof(events), e.GetType().Name, "Unknown list stream event."),
        }));
}
