using LupiraTasksApi.Core.Data;
using LupiraTasksApi.Core.Domain.Items;
using LupiraTasksApi.Core.Domain.Lists;
using LupiraTasksApi.Core.Domain.Shares;
using Xunit;

namespace LupiraTasksApi.UnitTests;

public sealed class ListChangeListenerTests
{
    [Fact]
    public void Takes_the_list_of_each_item_list_and_share_link_snapshot()
    {
        Guid itemList = Guid.CreateVersion7(), list = Guid.CreateVersion7(), linkList = Guid.CreateVersion7();
        object[] documents =
        [
            new Item { State = new ItemState { ListId = itemList } },
            new Item { State = new ItemState { ListId = itemList } },
            new TodoList { Id = list },
            new ShareLink { ListId = linkList },
            new object(),
        ];

        Assert.Equal(new HashSet<Guid> { itemList, list, linkList }, ListChangeListener.ListIdsOf(documents));
    }
}
