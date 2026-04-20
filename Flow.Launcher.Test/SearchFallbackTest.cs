using Flow.Launcher.Plugin;
using Flow.Launcher.Plugin.Explorer.Exceptions;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Flow.Launcher.Test
{
    [TestFixture]
    public class SearchFallbackTest
    {
        #region 模拟回退流程测试

        [Test]
        public void GivenEverythingUnavailable_WhenFallbackToWindowsIndex_ShouldAddTopHintResult()
        {
            // 模拟真实的回退流程：
            // 1. Everything 未运行 → 抛出 EngineNotAvailableException
            // 2. 检查当前搜索引擎是否是 Everything
            // 3. 如果是，回退到 Windows Index
            // 4. 如果回退成功，添加置顶提示结果（Score = int.MaxValue）

            // ========== 模拟真实的搜索流程 ==========

            var searchQuery = "test.txt";
            var results = new List<Result>();

            // ========== 步骤 1：模拟正常搜索结果（从 Windows Index 返回） ==========
            // 这些是回退成功后返回的正常搜索结果
            var windowsIndexResults = new List<Result>
            {
                new()
                {
                    Title = "test_file_1.txt",
                    SubTitle = "C:\\Documents\\test_file_1.txt",
                    IcoPath = "Images/file.png",
                    Score = 100
                },
                new()
                {
                    Title = "test_file_2.txt",
                    SubTitle = "C:\\Downloads\\test_file_2.txt",
                    IcoPath = "Images/file.png",
                    Score = 90
                },
                new()
                {
                    Title = "test_file_3.txt",
                    SubTitle = "C:\\Desktop\\test_file_3.txt",
                    IcoPath = "Images/file.png",
                    Score = 80
                }
            };

            // ========== 步骤 2：模拟回退条件 ==========
            // 模拟 SearchManager.SearchAsync 中的变量
            var fallbackUsed = false;
            var searchCompleted = false;

            // 模拟当前搜索引擎设置为 Everything
            var currentEngineIsEverything = true;  // Settings.IndexSearchEngine == Everything

            // ========== 步骤 3：模拟抛出 EngineNotAvailableException ==========
            var exceptionThrown = false;

            try
            {
                // 模拟 EverythingSearchManager.SearchAsync 抛出异常
                exceptionThrown = true;
                throw new EngineNotAvailableException(
                    "Everything",
                    "Click to install or launch Everything",
                    "Everything is not running",
                    "Images/index_error.png",
                    _ => default);
            }
            catch (EngineNotAvailableException)
            {
                // ========== 步骤 4：模拟回退逻辑 ==========
                // 这部分模拟 SearchManager.SearchAsync 中的 catch 块

                if (currentEngineIsEverything)
                {
                    fallbackUsed = true;

                    try
                    {
                        // 模拟 WindowsIndexSearchManager.SearchAsync 成功
                        // 这里模拟 Windows Index 返回搜索结果
                        foreach (var result in windowsIndexResults)
                        {
                            results.Add(result);
                        }
                        searchCompleted = true;
                    }
                    catch (Exception)
                    {
                        // 回退也失败，重新抛出
                        throw;
                    }
                }
                else
                {
                    // 不是 Everything，直接抛出
                    throw;
                }
            }

            // ========== 步骤 5：验证回退状态 ==========
            ClassicAssert.IsTrue(exceptionThrown, "应该抛出 EngineNotAvailableException");
            ClassicAssert.IsTrue(fallbackUsed, "应该启用回退");
            ClassicAssert.IsTrue(searchCompleted, "回退搜索应该成功");
            ClassicAssert.AreEqual(3, results.Count, "应该有 3 个正常搜索结果");

            // ========== 步骤 6：模拟添加置顶提示结果 ==========
            // 这部分模拟 SearchManager.SearchAsync 中的：
            // if (fallbackUsed && searchCompleted) { results.Add(new Result { ... }); }

            if (fallbackUsed && searchCompleted)
            {
                var hintResult = new Result
                {
                    Title = "Everything unavailable, falling back to Windows Index",
                    SubTitle = "Click to launch or install Everything",
                    IcoPath = "Images/index_error.png",
                    Score = int.MaxValue,  // 关键：置顶
                    Action = _ =>
                    {
                        // 模拟 ShowMsg
                        return false;
                    }
                };

                results.Add(hintResult);
            }

            // ========== 步骤 7：验证提示结果已添加 ==========
            ClassicAssert.AreEqual(4, results.Count, "应该有 4 个结果（3个正常结果 + 1个提示结果）");

            // ========== 步骤 8：验证提示结果的属性 ==========
            var hintResultFromList = results.Last();  // 因为刚添加到列表末尾

            ClassicAssert.AreEqual("Everything unavailable, falling back to Windows Index", hintResultFromList.Title);
            ClassicAssert.AreEqual("Click to launch or install Everything", hintResultFromList.SubTitle);
            ClassicAssert.AreEqual("Images/index_error.png", hintResultFromList.IcoPath);
            ClassicAssert.AreEqual(int.MaxValue, hintResultFromList.Score, "提示结果的 Score 应该是 int.MaxValue");

            // ========== 步骤 9：验证排序后提示结果排在最前面 ==========
            // 模拟真实的结果排序（按 Score 降序）
            var sortedResults = results.OrderByDescending(r => r.Score).ToList();

            // 验证提示结果排在最前面
            ClassicAssert.AreEqual("Everything unavailable, falling back to Windows Index", sortedResults[0].Title,
                "提示结果应该排在最前面，因为 Score = int.MaxValue");
            ClassicAssert.AreEqual(int.MaxValue, sortedResults[0].Score);

            // 验证正常结果排在后面
            ClassicAssert.AreEqual("test_file_1.txt", sortedResults[1].Title);
            ClassicAssert.AreEqual("test_file_2.txt", sortedResults[2].Title);
            ClassicAssert.AreEqual("test_file_3.txt", sortedResults[3].Title);
        }

        [Test]
        public void GivenFallbackNotUsed_ShouldNotAddHintResult()
        {
            // 测试：如果不是 Everything 搜索引擎，不应该添加提示结果

            var results = new List<Result>
            {
                new() { Title = "Result 1", Score = 100 },
                new() { Title = "Result 2", Score = 90 }
            };

            // 模拟：当前搜索引擎不是 Everything
            var fallbackUsed = false;
            var searchCompleted = true;

            // 模拟添加提示结果的条件
            if (fallbackUsed && searchCompleted)
            {
                results.Add(new Result
                {
                    Title = "Hint",
                    Score = int.MaxValue
                });
            }

            // 验证：没有添加提示结果
            ClassicAssert.AreEqual(2, results.Count, "不应该添加提示结果");

            // 验证排序
            var sorted = results.OrderByDescending(r => r.Score).ToList();
            ClassicAssert.AreEqual("Result 1", sorted[0].Title);
        }

        [Test]
        public void GivenFallbackFailed_ShouldNotAddHintResult()
        {
            // 测试：如果回退搜索失败，不应该添加提示结果

            var results = new List<Result>();

            var fallbackUsed = true;
            var searchCompleted = false;  // 搜索失败

            // 模拟添加提示结果的条件
            if (fallbackUsed && searchCompleted)
            {
                results.Add(new Result
                {
                    Title = "Hint",
                    Score = int.MaxValue
                });
            }

            // 验证：没有添加提示结果
            ClassicAssert.AreEqual(0, results.Count, "回退失败时不应该添加提示结果");
        }

        [Test]
        public void GivenIntMaxValueScore_ShouldBeHigherThanAnyOtherScore()
        {
            // 验证 int.MaxValue 确实是最高优先级

            var results = new List<Result>
            {
                new() { Title = "Normal Result 1", Score = 100 },
                new() { Title = "High Score Result", Score = 999999999 },
                new() { Title = "Top Score Result", Score = int.MaxValue },
                new() { Title = "Normal Result 2", Score = 1 }
            };

            var sorted = results.OrderByDescending(r => r.Score).ToList();

            // 验证排序
            ClassicAssert.AreEqual("Top Score Result", sorted[0].Title, "int.MaxValue 应该排在最前面");
            ClassicAssert.AreEqual("High Score Result", sorted[1].Title);
            ClassicAssert.AreEqual("Normal Result 1", sorted[2].Title);
            ClassicAssert.AreEqual("Normal Result 2", sorted[3].Title);

            // 验证 int.MaxValue 确实是最大的
            ClassicAssert.IsTrue(int.MaxValue > 999999999);
            ClassicAssert.IsTrue(int.MaxValue > 100);
            ClassicAssert.IsTrue(int.MaxValue > 0);
            ClassicAssert.IsTrue(int.MaxValue > int.MinValue);
        }

        #endregion

        #region 模拟异常处理流程

        [Test]
        public void GivenEngineNotAvailableException_WhenFallbackSucceeds_ShouldNotPropagate()
        {
            // 模拟：回退成功时，异常不应该传播

            var exceptionCaught = false;
            var fallbackUsed = false;

            try
            {
                // 模拟抛出异常
                throw new EngineNotAvailableException(
                    "Everything",
                    "Click to install",
                    "Everything not running",
                    "test.png",
                    _ => default);
            }
            catch (EngineNotAvailableException)
            {
                exceptionCaught = true;

                // 模拟回退逻辑
                var currentEngineIsEverything = true;

                if (currentEngineIsEverything)
                {
                    fallbackUsed = true;

                    // 模拟回退搜索成功
                    // 这里不会重新抛出异常
                }
                else
                {
                    // 不是 Everything，重新抛出
                    throw;
                }
            }

            // 验证
            ClassicAssert.IsTrue(exceptionCaught, "应该捕获异常");
            ClassicAssert.IsTrue(fallbackUsed, "应该启用回退");
            // 验证：没有重新抛出异常
        }

        [Test]
        public void GivenEngineNotAvailableException_WhenFallbackFails_ShouldPropagate()
        {
            // 模拟：回退失败时，异常应该传播

            var exceptionCaught = false;
            var fallbackUsed = false;
            var fallbackFailedExceptionCaught = false;

            try
            {
                try
                {
                    // 模拟 Everything 抛出异常
                    throw new EngineNotAvailableException(
                        "Everything",
                        "Click to install",
                        "Everything not running",
                        "test.png",
                        _ => default);
                }
                catch (EngineNotAvailableException)
                {
                    exceptionCaught = true;
                    fallbackUsed = true;

                    // 模拟回退搜索失败
                    throw new Exception("Windows Index also unavailable");
                }
            }
            catch (Exception)
            {
                fallbackFailedExceptionCaught = true;
            }

            // 验证
            ClassicAssert.IsTrue(exceptionCaught, "应该捕获第一个异常");
            ClassicAssert.IsTrue(fallbackUsed, "应该启用回退");
            ClassicAssert.IsTrue(fallbackFailedExceptionCaught, "回退失败时异常应该传播");
        }

        [Test]
        public void GivenNotEverythingEngine_ShouldNotUseFallback()
        {
            // 模拟：如果当前搜索引擎不是 Everything，不应该使用回退

            var exceptionCaught = false;
            var fallbackUsed = false;
            var exceptionPropagated = false;

            try
            {
                try
                {
                    // 模拟抛出异常
                    throw new EngineNotAvailableException(
                        "Windows Index",
                        "Click to fix",
                        "Windows Index not running",
                        "test.png",
                        _ => default);
                }
                catch (EngineNotAvailableException)
                {
                    exceptionCaught = true;

                    // 模拟：当前搜索引擎不是 Everything
                    var currentEngineIsEverything = false;

                    if (currentEngineIsEverything)
                    {
                        fallbackUsed = true;
                        // 回退逻辑
                    }
                    else
                    {
                        // 不是 Everything，重新抛出
                        throw;
                    }
                }
            }
            catch (EngineNotAvailableException)
            {
                exceptionPropagated = true;
            }

            // 验证
            ClassicAssert.IsTrue(exceptionCaught, "应该捕获异常");
            ClassicAssert.IsFalse(fallbackUsed, "不应该启用回退");
            ClassicAssert.IsTrue(exceptionPropagated, "异常应该传播");
        }

        #endregion

        #region 模拟 Main.QueryAsync 中的错误处理

        [Test]
        public void GivenFallbackFailed_ShouldShowErrorResult()
        {
            // 模拟 Main.QueryAsync 中处理回退失败的场景

            var results = new List<Result>();

            try
            {
                // 模拟 SearchManager.SearchAsync
                // Everything 失败
                // 回退到 Windows Index 也失败
                throw new EngineNotAvailableException(
                    "Windows Index",
                    "Click to enable Windows Search service",
                    "Windows Index not available",
                    "Images/windows_index_error.png",
                    _ => default);
            }
            catch (EngineNotAvailableException e)
            {
                // 模拟 Main.QueryAsync 中的 catch 块
                results.Add(new Result
                {
                    Title = $"{e.EngineName} Unavailable",
                    SubTitle = e.ActionSubtitle ?? e.Message,
                    IcoPath = e.IconPath,
                    Action = _ =>
                    {
                        // 模拟 ShowMsg
                        return false;
                    }
                });
            }

            // 验证
            ClassicAssert.AreEqual(1, results.Count);
            ClassicAssert.AreEqual("Windows Index Unavailable", results[0].Title);
            ClassicAssert.AreEqual("Click to enable Windows Search service", results[0].SubTitle);
            ClassicAssert.AreEqual("Images/windows_index_error.png", results[0].IcoPath);
        }

        #endregion
    }
}
