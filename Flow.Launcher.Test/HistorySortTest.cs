using Flow.Launcher.Plugin;
using Flow.Launcher.Storage;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Flow.Launcher.Test
{
    [TestFixture]
    public class HistorySortTest
    {
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            ReferenceHandler = ReferenceHandler.Preserve,
            PropertyNamingPolicy = null,
            WriteIndented = true
        };

        #region 完整流程测试：模拟真实的保存-加载-排序

        [Test]
        public void GivenHistory_WhenUpdatedAndSaved_ShouldLoadWithCorrectOrder()
        {
            // 模拟真实流程：
            // 1. 应用启动时加载历史记录（Load）
            // 2. 用户使用时更新历史项（更新 ExecutedDateTime）
            // 3. 应用退出时保存（Save）
            // 4. 下次应用启动时加载（Load）
            // 5. 首页刷新时按时间排序

            // ========== 步骤 1：模拟应用启动，加载初始历史记录 ==========
            var history = new History();

            var now = DateTime.Now;

            var resultA = new Result
            {
                Title = "Notepad",
                SubTitle = "C:\\Windows\\system32\\notepad.exe",
                PluginID = "plugin-program",
                OriginQuery = new Query { TrimmedQuery = "notepad" },
                RecordKey = "key-notepad"
            };
            history.Add(resultA);

            System.Threading.Thread.Sleep(10);

            var resultB = new Result
            {
                Title = "Calculator",
                SubTitle = "C:\\Windows\\system32\\calc.exe",
                PluginID = "plugin-program",
                OriginQuery = new Query { TrimmedQuery = "calc" },
                RecordKey = "key-calc"
            };
            history.Add(resultB);

            System.Threading.Thread.Sleep(10);

            var resultC = new Result
            {
                Title = "Chrome",
                SubTitle = "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe",
                PluginID = "plugin-program",
                OriginQuery = new Query { TrimmedQuery = "chrome" },
                RecordKey = "key-chrome"
            };
            history.Add(resultC);

            // 设置初始执行时间（模拟之前的使用记录）
            history.LastOpenedHistoryItems[0].ExecutedDateTime = now.AddHours(-3);  // Notepad - 3小时前
            history.LastOpenedHistoryItems[1].ExecutedDateTime = now.AddHours(-2);  // Calculator - 2小时前
            history.LastOpenedHistoryItems[2].ExecutedDateTime = now.AddHours(-1);  // Chrome - 1小时前

            // ========== 步骤 2：验证初始排序 ==========
            var initialSorted = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 初始排序：Chrome (1小时前) → Calculator (2小时前) → Notepad (3小时前)
            ClassicAssert.AreEqual("Chrome", initialSorted[0].Title);
            ClassicAssert.AreEqual("Calculator", initialSorted[1].Title);
            ClassicAssert.AreEqual("Notepad", initialSorted[2].Title);

            // ========== 步骤 3：模拟用户从首页选中 Notepad（更新 ExecutedDateTime） ==========
            // 这模拟 MainViewModel.GetHistoryItems 中的行为：
            // foreach (var item in historyItems)
            // {
            //     copiedItem.AsyncAction = async c =>
            //     {
            //         item.ExecutedDateTime = DateTime.Now;  // 直接更新原始对象
            //         ...
            //     };
            // }

            // 模拟首页显示时的排序
            var historyItems = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 找到 Notepad 项（此时排在最后）
            var notepadItem = historyItems.First(x => x.Title == "Notepad");

            // 模拟用户选中：更新原始对象的 ExecutedDateTime
            // 注意：historyItems 是 OrderByDescending 的结果，其中的 item 是原始对象的引用
            notepadItem.ExecutedDateTime = DateTime.Now;  // 设为当前最新时间

            // ========== 步骤 4：验证更新后立即生效的排序 ==========
            var updatedSorted = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 更新后排序：Notepad (最新) → Chrome → Calculator
            ClassicAssert.AreEqual("Notepad", updatedSorted[0].Title, "Notepad 应该排在最前面，因为刚被选中");
            ClassicAssert.AreEqual("Chrome", updatedSorted[1].Title);
            ClassicAssert.AreEqual("Calculator", updatedSorted[2].Title);

            // ========== 步骤 5：模拟应用退出时保存（序列化） ==========
            var json = JsonSerializer.Serialize(history, _jsonOptions);

            // ========== 步骤 6：模拟下次应用启动时加载（反序列化） ==========
            var loadedHistory = JsonSerializer.Deserialize<History>(json, _jsonOptions);

            // ========== 步骤 7：验证加载后的数据完整性 ==========
            ClassicAssert.IsNotNull(loadedHistory);
            ClassicAssert.AreEqual(3, loadedHistory.LastOpenedHistoryItems.Count);

            // ========== 步骤 8：验证重开后排序保持一致 ==========
            var loadedSorted = loadedHistory.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 重开后排序应该和保存前一致：Notepad → Chrome → Calculator
            ClassicAssert.AreEqual("Notepad", loadedSorted[0].Title, "重开后 Notepad 仍应排在最前面");
            ClassicAssert.AreEqual("Chrome", loadedSorted[1].Title);
            ClassicAssert.AreEqual("Calculator", loadedSorted[2].Title);

            // ========== 步骤 9：验证 ExecutedDateTime 保持不变 ==========
            // 比较更新后的时间
            var savedNotepad = loadedSorted[0];
            ClassicAssert.IsTrue(savedNotepad.ExecutedDateTime > now);
        }

        [Test]
        public void GivenMultipleUpdates_WhenSaved_ShouldPreserveAllUpdates()
        {
            // 模拟多次更新的场景

            var history = new History();
            var now = DateTime.Now;

            for (int i = 0; i < 5; i++)
            {
                var result = new Result
                {
                    Title = $"App {i + 1}",
                    SubTitle = $"C:\\Path\\App{i + 1}.exe",
                    PluginID = "plugin-test",
                    OriginQuery = new Query { TrimmedQuery = $"app{i + 1}" },
                    RecordKey = $"key-app{i + 1}"
                };
                history.Add(result);

                // 设置初始时间（从5小时前到1小时前）
                history.LastOpenedHistoryItems[i].ExecutedDateTime = now.AddHours(-(5 - i));
            }

            // 初始排序：App 5 (1小时前) → App 4 → App 3 → App 2 → App 1 (5小时前)
            var initialSorted = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            ClassicAssert.AreEqual("App 5", initialSorted[0].Title);
            ClassicAssert.AreEqual("App 1", initialSorted[4].Title);

            // 模拟用户顺序选中：App 1 → App 2 → App 3
            var historyItems = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 找到对应的项并更新（模拟首页选中）
            var app1 = historyItems.First(x => x.Title == "App 1");
            app1.ExecutedDateTime = now.AddMinutes(30);  // 30分钟后

            var app2 = historyItems.First(x => x.Title == "App 2");
            app2.ExecutedDateTime = now.AddMinutes(20);  // 20分钟后（比 App 1 更早）

            var app3 = historyItems.First(x => x.Title == "App 3");
            app3.ExecutedDateTime = now.AddMinutes(40);  // 40分钟后（最新）

            // 验证更新后的排序
            var afterUpdate = history.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            // 排序：App 3 (40分钟) → App 1 (30分钟) → App 2 (20分钟) → App 5 → App 4
            ClassicAssert.AreEqual("App 3", afterUpdate[0].Title);
            ClassicAssert.AreEqual("App 1", afterUpdate[1].Title);
            ClassicAssert.AreEqual("App 2", afterUpdate[2].Title);

            // 保存并加载
            var json = JsonSerializer.Serialize(history, _jsonOptions);
            var loaded = JsonSerializer.Deserialize<History>(json, _jsonOptions);

            // 验证重开后排序
            var afterLoad = loaded.LastOpenedHistoryItems
                .OrderByDescending(x => x.ExecutedDateTime)
                .ToList();

            ClassicAssert.AreEqual("App 3", afterLoad[0].Title, "重开后 App 3 仍应排在最前面");
            ClassicAssert.AreEqual("App 1", afterLoad[1].Title);
            ClassicAssert.AreEqual("App 2", afterLoad[2].Title);
        }

        #endregion

        #region 真实存储模拟：使用临时文件

        [Test]
        public void GivenHistory_WhenSavedToFile_ShouldLoadCorrectly()
        {
            // 模拟真实的文件存储流程

            var tempDir = Path.Combine(Path.GetTempPath(), "FlowLauncher_Test_" + Guid.NewGuid());
            Directory.CreateDirectory(tempDir);

            try
            {
                var history = new History();
                var now = DateTime.Now;

                var resultA = new Result
                {
                    Title = "File Explorer",
                    SubTitle = "C:\\Windows\\explorer.exe",
                    PluginID = "plugin-system",
                    OriginQuery = new Query { TrimmedQuery = "explorer" },
                    RecordKey = "key-explorer"
                };
                history.Add(resultA);

                var resultB = new Result
                {
                    Title = "Settings",
                    SubTitle = "ms-settings:",
                    PluginID = "plugin-system",
                    OriginQuery = new Query { TrimmedQuery = "settings" },
                    RecordKey = "key-settings"
                };
                history.Add(resultB);

                // 设置时间
                history.LastOpenedHistoryItems[0].ExecutedDateTime = now.AddHours(-5);  // Explorer
                history.LastOpenedHistoryItems[1].ExecutedDateTime = now.AddHours(-1);  // Settings

                // 模拟用户选中 Explorer（更新时间）
                var explorerItem = history.LastOpenedHistoryItems.First(x => x.Title == "File Explorer");
                explorerItem.ExecutedDateTime = now;  // 设为最新

                // 保存到文件（模拟 FlowLauncherJsonStorage.Save）
                var json = JsonSerializer.Serialize(history, _jsonOptions);
                var filePath = Path.Combine(tempDir, "History.json");
                File.WriteAllText(filePath, json);

                // 验证更新后的排序
                var beforeSave = history.LastOpenedHistoryItems
                    .OrderByDescending(x => x.ExecutedDateTime)
                    .ToList();

                ClassicAssert.AreEqual("File Explorer", beforeSave[0].Title);

                // 从文件加载（模拟下次启动）
                var loadedJson = File.ReadAllText(filePath);
                var loaded = JsonSerializer.Deserialize<History>(loadedJson, _jsonOptions);

                // 验证重开后排序
                var afterLoad = loaded.LastOpenedHistoryItems
                    .OrderByDescending(x => x.ExecutedDateTime)
                    .ToList();

                ClassicAssert.AreEqual("File Explorer", afterLoad[0].Title, "重开后 Explorer 仍应排在最前面");
                ClassicAssert.AreEqual("Settings", afterLoad[1].Title);

                // 验证时间保持
                ClassicAssert.AreEqual(now, afterLoad[0].ExecutedDateTime);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        #endregion

        #region 首页副本验证

        [Test]
        public void GivenHomepageCopy_WhenModified_ShouldNotAffectOriginal()
        {
            // 验证首页显示的副本和原始对象是独立的

            var history = new History();

            var result = new Result
            {
                Title = "Original App",
                SubTitle = "C:\\Original\\App.exe",
                PluginID = "plugin-original",
                OriginQuery = new Query { TrimmedQuery = "original" },
                RecordKey = "key-original"
            };
            history.Add(result);

            var originalItem = history.LastOpenedHistoryItems[0];
            var originalTitle = originalItem.Title;
            var originalPluginID = originalItem.PluginID;
            var originalTime = originalItem.ExecutedDateTime;

            // 模拟首页创建副本（GetHistoryItems 中的 DeepCopyForHistoryStyle）
            var homepageCopy = originalItem.DeepCopyForHistoryStyle(isHistoryStyleLastOpened: true);

            // 验证副本属性
            ClassicAssert.AreEqual(string.Empty, homepageCopy.PluginID, "首页副本的 PluginID 应为空");
            ClassicAssert.AreEqual(originalTitle, homepageCopy.Title);
            ClassicAssert.AreEqual(originalTime, homepageCopy.ExecutedDateTime);

            // 修改副本（模拟首页显示时的操作）
            homepageCopy.Title = "Modified Title";
            homepageCopy.ExecutedDateTime = DateTime.Now.AddDays(1);

            // 验证原始对象未受影响
            ClassicAssert.AreEqual(originalTitle, originalItem.Title, "原始对象的 Title 不应被副本修改");
            ClassicAssert.AreEqual(originalPluginID, originalItem.PluginID, "原始对象的 PluginID 不应被副本修改");
            ClassicAssert.AreEqual(originalTime, originalItem.ExecutedDateTime, "原始对象的 ExecutedDateTime 不应被副本修改");
        }

        [Test]
        public void GivenHomepageCopyWithEmptyPluginID_ShouldNotBeAddedToHistory()
        {
            // 验证首页副本不会被重复添加到历史记录

            var history = new History();

            var result = new Result
            {
                Title = "Test App",
                SubTitle = "C:\\Test\\App.exe",
                PluginID = "plugin-test",
                OriginQuery = new Query { TrimmedQuery = "test" },
                RecordKey = "key-test"
            };
            history.Add(result);

            // 验证添加成功
            ClassicAssert.AreEqual(1, history.LastOpenedHistoryItems.Count);

            // 模拟首页副本（PluginID 为空）
            var originalItem = history.LastOpenedHistoryItems[0];
            var homepageCopy = originalItem.DeepCopyForHistoryStyle(isHistoryStyleLastOpened: true);

            // 创建一个 Result 对象，模拟用户选中首页副本后的行为
            var homepageResult = new Result
            {
                Title = homepageCopy.Title,
                SubTitle = homepageCopy.SubTitle,
                PluginID = homepageCopy.PluginID,  // 空字符串
                OriginQuery = new Query { TrimmedQuery = "test" },
                RecordKey = "key-test"
            };

            // 尝试添加到历史记录
            history.Add(homepageResult);

            // 验证不会重复添加
            ClassicAssert.AreEqual(1, history.LastOpenedHistoryItems.Count, "首页副本不应被添加到历史记录");
        }

        #endregion
    }
}
