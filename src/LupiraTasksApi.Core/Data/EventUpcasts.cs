using LupiraTasksApi.Core.Domain.Items.Events;

namespace LupiraTasksApi.Core.Data;

/// <summary>Reads persisted older event schemas as their current shape.</summary>
internal static class EventUpcasts
{
    public static ItemDueDateSetV2 DueDateSet(ItemDueDateSet old) =>
        new(old.ItemId, DueOn: null, old.DueAt, old.OccurredAt, old.CommandId);

    public static ItemImportedV2 Imported(ItemImported old) =>
        new(old.ItemId, old.ListId, old.Uid, old.Title, old.Notes, DueOn: null, old.DueAt, old.Status, old.CompletedAt,
            old.Tags, old.SortOrder, old.ImportSource, old.OccurredAt, old.CommandId, old.Priority);
}
