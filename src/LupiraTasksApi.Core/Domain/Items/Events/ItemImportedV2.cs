using System.Text.Json.Serialization;

namespace LupiraTasksApi.Core.Domain.Items.Events;

/// <summary>
/// A whole-item write imported from an external task client. Carries the parsed modeled
/// fields plus the client's original payload (<see cref="ImportSource"/>) for lossless round-trip of
/// properties this model doesn't represent. Competes per-field through the same per-field LWW
/// guards as the granular REST/MCP events, keyed on (OccurredAt, CommandId) — so an import and
/// a concurrent REST edit converge field-by-field. When it is the first event on a stream it
/// also establishes ListId / Uid / CreatedAt (imported item).
/// </summary>
public sealed record ItemImportedV2(
    Guid ItemId,
    Guid ListId,
    string Uid,
    string Title,
    string? Notes,
    DateOnly? DueOn,
    DateTimeOffset? DueAt,
    ItemStatus Status,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<Guid> Tags,
    string SortOrder,
    [property: JsonPropertyName("SourceVtodo")] string ImportSource,
    DateTimeOffset OccurredAt,
    Guid CommandId,
    int Priority);
