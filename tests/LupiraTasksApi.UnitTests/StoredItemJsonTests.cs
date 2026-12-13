using System.Text;
using LupiraTasksApi.Core.Data;
using LupiraTasksApi.Core.Domain;
using LupiraTasksApi.Core.Domain.Items;
using LupiraTasksApi.Core.Domain.Items.Events;
using Marten;
using Xunit;

namespace LupiraTasksApi.UnitTests;

public class StoredItemJsonTests
{
    private static readonly ISerializer Serializer = MartenSerializer();

    [Fact]
    public void Stored_v1_import_binds_its_payload_upcasts_and_applies()
    {
        var v1 = Read<ItemImported>("""
            {"ItemId":"0190a000-0000-7000-8000-000000000301","ListId":"0190a000-0000-7000-8000-000000000302",
             "Uid":"phone-uid","Title":"From phone","Notes":null,"DueAt":"2026-06-20T21:59:00+00:00","Status":"Open",
             "CompletedAt":null,"Tags":[],"SortOrder":"a0","SourceVtodo":"RAW-V1",
             "OccurredAt":"2026-06-06T12:00:00+00:00","CommandId":"0190a000-0000-7000-8000-0000000003c0","Priority":3}
            """);

        var s = new ItemState();
        ItemLww.ApplyImported(s, EventUpcasts.Imported(v1), actor: "a@x.test");

        Assert.Equal("RAW-V1", v1.ImportSource);
        Assert.Equal("RAW-V1", s.ImportSource);
        Assert.Equal("From phone", s.Title);
        Assert.Equal(new DateTimeOffset(2026, 6, 20, 21, 59, 0, TimeSpan.Zero), s.DueAt);
        Assert.Equal(3, s.Priority);
    }

    [Fact]
    public void Stored_v2_import_binds_its_payload_and_applies()
    {
        var v2 = Read<ItemImportedV2>("""
            {"ItemId":"0190a000-0000-7000-8000-000000000301","ListId":"0190a000-0000-7000-8000-000000000302",
             "Uid":"phone-uid","Title":"From phone","Notes":"n","DueOn":"2026-06-20","DueAt":null,"Status":"Done",
             "CompletedAt":"2026-06-06T12:00:00+00:00","Tags":[],"SortOrder":"a0","SourceVtodo":"RAW-V2",
             "OccurredAt":"2026-06-06T12:00:00+00:00","CommandId":"0190a000-0000-7000-8000-0000000003c0","Priority":1}
            """);

        var s = new ItemState();
        ItemLww.ApplyImported(s, v2, actor: "a@x.test");

        Assert.Equal("RAW-V2", v2.ImportSource);
        Assert.Equal("RAW-V2", s.ImportSource);
        Assert.Equal(new DateOnly(2026, 6, 20), s.DueOn);
        Assert.Equal(ItemStatus.Done, s.Status);
    }

    [Fact]
    public void Item_state_keeps_its_stored_import_property_names()
    {
        var s = Read<ItemState>("""
            {"SourceVtodo":"RAW","VtodoTs":"2026-06-06T12:00:00+00:00","VtodoCmd":"0190a000-0000-7000-8000-0000000003c0"}
            """);

        Assert.Equal("RAW", s.ImportSource);
        Assert.Equal(new DateTimeOffset(2026, 6, 6, 12, 0, 0, TimeSpan.Zero), s.ImportTs);
        Assert.Equal(Guid.Parse("0190a000-0000-7000-8000-0000000003c0"), s.ImportCmd);

        var json = Serializer.ToJson(s);
        Assert.Contains("\"SourceVtodo\":\"RAW\"", json);
        Assert.Contains("\"VtodoTs\":", json);
        Assert.Contains("\"VtodoCmd\":", json);
    }

    private static ISerializer MartenSerializer()
    {
        var opts = new StoreOptions();
        opts.UseSystemTextJsonForSerialization(Weasel.Core.EnumStorage.AsString);
        return opts.Serializer();
    }

    private static T Read<T>(string json) => Serializer.FromJson<T>(new MemoryStream(Encoding.UTF8.GetBytes(json)));
}
