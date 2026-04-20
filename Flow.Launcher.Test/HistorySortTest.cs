using Flow.Launcher.Plugin;
using Flow.Launcher.Storage;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Flow.Launcher.Test
{
    [TestFixture]
    public class HistorySortTest
    {
        #region 历史结果排序测试

        [Test]
        public void GivenHistoryItems_WhenOrderedByExecutedDateTime_ShouldBeDescending()
        {
            var historyItems = new List<LastOpenedHistoryResult>
            {
                new()
                {
                    Title = "Oldest",
                    ExecutedDateTime = DateTime.Now.AddHours(-3),
                    Query = "oldest"
                },
                new()
                {
                    Title = "Middle",
                    ExecutedDateTime = DateTime.Now.AddHours(-2),
                    Query = "middle"
                },
                new()
                {
                    Title = "Newest",
                    ExecutedDateTime = DateTime.Now.AddHours(-1),
                    Query = "newest"
                }
            };

            var sortedItems = historyItems.OrderByDescending(x => x.ExecutedDateTime).ToList();

            ClassicAssert.AreEqual("Newest", sortedItems[0].Title);
            ClassicAssert.AreEqual("Middle", sortedItems[1].Title);
            ClassicAssert.AreEqual("Oldest", sortedItems[2].Title);
        }

        [Test]
        public void GivenHistoryItem_WhenExecutedDateTimeUpdated_ShouldReflectInSort()
        {
            var historyItems = new List<LastOpenedHistoryResult>
            {
                new()
                {
                    Title = "ItemA",
                    ExecutedDateTime = DateTime.Now.AddHours(-2),
                    Query = "itemA",
                    PluginID = "plugin1"
                },
                new()
                {
                    Title = "ItemB",
                    ExecutedDateTime = DateTime.Now.AddHours(-1),
                    Query = "itemB",
                    PluginID = "plugin1"
                }
            };

            var sortedBefore = historyItems.OrderByDescending(x => x.ExecutedDateTime).ToList();
            ClassicAssert.AreEqual("ItemB", sortedBefore[0].Title);

            historyItems[0].ExecutedDateTime = DateTime.Now;

            var sortedAfter = historyItems.OrderByDescending(x => x.ExecutedDateTime).ToList();
            ClassicAssert.AreEqual("ItemA", sortedAfter[0].Title);
        }

        #endregion

        #region 引用类型测试 - 验证 item 是原始对象引用

        [Test]
        public void GivenHistoryItemInForeach_WhenModified_ShouldAffectOriginalList()
        {
            var originalList = new List<LastOpenedHistoryResult>
            {
                new()
                {
                    Title = "TestItem",
                    ExecutedDateTime = DateTime.Now.AddHours(-1),
                    Query = "test",
                    PluginID = "plugin1"
                }
            };

            var originalTime = originalList[0].ExecutedDateTime;

            foreach (var item in originalList)
            {
                item.ExecutedDateTime = DateTime.Now.AddHours(1);
            }

            ClassicAssert.IsTrue(originalList[0].ExecutedDateTime > originalTime);
            ClassicAssert.AreEqual(originalList[0], originalList[0]);
        }

        [Test]
        public void GivenHistoryItemInLambda_WhenModified_ShouldAffectOriginalObject()
        {
            var originalList = new List<LastOpenedHistoryResult>
            {
                new()
                {
                    Title = "TestItem",
                    ExecutedDateTime = DateTime.Now.AddHours(-1),
                    Query = "test",
                    PluginID = "plugin1"
                }
            };

            var originalTime = originalList[0].ExecutedDateTime;

            Action actionToSimulateAsyncAction = null;

            foreach (var item in originalList)
            {
                actionToSimulateAsyncAction = () =>
                {
                    item.ExecutedDateTime = DateTime.Now.AddHours(1);
                };
            }

            actionToSimulateAsyncAction?.Invoke();

            ClassicAssert.IsTrue(originalList[0].ExecutedDateTime > originalTime);
        }

        #endregion

        #region DeepCopyForHistoryStyle 测试

        [Test]
        public void GivenHistoryItem_WhenDeepCopyForHistoryStyle_ShouldHaveEmptyPluginID()
        {
            var original = new LastOpenedHistoryResult
            {
                Title = "Test",
                SubTitle = "Test Subtitle",
                PluginID = "test-plugin-id",
                Query = "test",
                ExecutedDateTime = DateTime.Now,
                OriginQuery = new Query { TrimmedQuery = "test" }
            };

            var copy = original.DeepCopyForHistoryStyle(isHistoryStyleLastOpened: true);

            ClassicAssert.AreEqual(string.Empty, copy.PluginID);
            ClassicAssert.AreEqual("Test", copy.Title);
            ClassicAssert.AreEqual(original.ExecutedDateTime, copy.ExecutedDateTime);
        }

        [Test]
        public void GivenHistoryItem_WhenDeepCopyForHistoryStyle_ShouldBeIndependentObject()
        {
            var original = new LastOpenedHistoryResult
            {
                Title = "Original",
                SubTitle = "Original Subtitle",
                PluginID = "test-plugin-id",
                Query = "original",
                ExecutedDateTime = DateTime.Now.AddHours(-1),
                OriginQuery = new Query { TrimmedQuery = "original" }
            };

            var copy = original.DeepCopyForHistoryStyle(isHistoryStyleLastOpened: true);

            copy.Title = "Modified";
            copy.ExecutedDateTime = DateTime.Now;

            ClassicAssert.AreEqual("Original", original.Title);
            ClassicAssert.IsTrue(original.ExecutedDateTime < copy.ExecutedDateTime);
        }

        #endregion

        #region History.Add 测试

        [Test]
        public void GivenValidResult_WhenAddedToHistory_ShouldBeInLastOpenedHistoryItems()
        {
            var history = new History();

            var result = new Result
            {
                Title = "Test Result",
                SubTitle = "Test Subtitle",
                PluginID = "test-plugin",
                OriginQuery = new Query { TrimmedQuery = "test" },
                RecordKey = "key-test"
            };

            history.Add(result);

            ClassicAssert.AreEqual(1, history.LastOpenedHistoryItems.Count);
            ClassicAssert.AreEqual("Test Result", history.LastOpenedHistoryItems[0].Title);
        }

        [Test]
        public void GivenHomepageHistoryItem_WhenPluginIDIsEmpty_ShouldNotBeAddedToHistory()
        {
            var history = new History();

            var homepageResult = new Result
            {
                Title = "Homepage Item",
                SubTitle = "Homepage Subtitle",
                PluginID = string.Empty,
                OriginQuery = new Query { TrimmedQuery = "homepage" },
                RecordKey = "key-homepage"
            };

            history.Add(homepageResult);

            ClassicAssert.AreEqual(0, history.LastOpenedHistoryItems.Count);
        }

        [Test]
        public void GivenResultWithEmptyQuery_WhenAddedToHistory_ShouldNotBeAdded()
        {
            var history = new History();

            var result = new Result
            {
                Title = "Test Result",
                SubTitle = "Test Subtitle",
                PluginID = "test-plugin",
                OriginQuery = new Query { TrimmedQuery = string.Empty },
                RecordKey = "key-test"
            };

            history.Add(result);

            ClassicAssert.AreEqual(0, history.LastOpenedHistoryItems.Count);
        }

        #endregion

        #region 序列化/反序列化测试 - 验证重开后顺序保持

        [Test]
        public void GivenHistory_WhenSerializedAndDeserialized_ShouldPreserveExecutedDateTime()
        {
            var originalHistory = new History();

            var result1 = new Result
            {
                Title = "Older Item",
                SubTitle = "Older Subtitle",
                PluginID = "plugin1",
                OriginQuery = new Query { TrimmedQuery = "older" },
                RecordKey = "key-older"
            };
            originalHistory.Add(result1);

            System.Threading.Thread.Sleep(10);

            var result2 = new Result
            {
                Title = "Newer Item",
                SubTitle = "Newer Subtitle",
                PluginID = "plugin2",
                OriginQuery = new Query { TrimmedQuery = "newer" },
                RecordKey = "key-newer"
            };
            originalHistory.Add(result2);

            originalHistory.LastOpenedHistoryItems[0].ExecutedDateTime = DateTime.Now.AddHours(-2);
            originalHistory.LastOpenedHistoryItems[1].ExecutedDateTime = DateTime.Now.AddHours(-1);

            var options = new JsonSerializerOptions
            {
                ReferenceHandler = ReferenceHandler.Preserve,
                PropertyNamingPolicy = null,
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(originalHistory, options);
            var deserializedHistory = JsonSerializer.Deserialize<History>(json, options);

            ClassicAssert.IsNotNull(deserializedHistory);
            ClassicAssert.AreEqual(2, deserializedHistory.LastOpenedHistoryItems.Count);

            var sortedItems = deserializedHistory.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            ClassicAssert.AreEqual("Newer Item", sortedItems[0].Title);
            ClassicAssert.AreEqual("Older Item", sortedItems[1].Title);
        }

        #endregion

        #region 模拟首页历史项选中测试

        [Test]
        public void GivenHistoryList_WhenIteratedAndItemModified_ShouldAffectOriginalList()
        {
            var historyList = new List<LastOpenedHistoryResult>
            {
                new()
                {
                    Title = "Item 1",
                    ExecutedDateTime = DateTime.Now.AddHours(-2),
                    Query = "item1",
                    PluginID = "plugin1"
                },
                new()
                {
                    Title = "Item 2",
                    ExecutedDateTime = DateTime.Now.AddHours(-1),
                    Query = "item2",
                    PluginID = "plugin2"
                }
            };

            var orderedItems = historyList.OrderByDescending(x => x.ExecutedDateTime).ToList();

            ClassicAssert.AreEqual("Item 2", orderedItems[0].Title);
            ClassicAssert.AreEqual("Item 1", orderedItems[1].Title);

            var actions = new List<Action>();

            foreach (var item in orderedItems)
            {
                var capturedItem = item;
                actions.Add(() =>
                {
                    capturedItem.ExecutedDateTime = DateTime.Now.AddHours(1);
                });
            }

            actions[1].Invoke();

            var newOrderedItems = historyList.OrderByDescending(x => x.ExecutedDateTime).ToList();

            ClassicAssert.AreEqual("Item 1", newOrderedItems[0].Title);
            ClassicAssert.AreEqual("Item 2", newOrderedItems[1].Title);
        }

        #endregion
    }
}
