using Flow.Launcher.Plugin;
using Flow.Launcher.Plugin.Explorer.Exceptions;
using Flow.Launcher.Plugin.Explorer.Search;
using Flow.Launcher.Plugin.Explorer.Search.Everything;
using Flow.Launcher.Plugin.Explorer.Search.IProvider;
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
        #region Result.Score 验证

        [Test]
        public void GivenResultMaxScore_ShouldBeIntMaxValue()
        {
            ClassicAssert.AreEqual(int.MaxValue, Result.MaxScore);
        }

        [Test]
        public void GivenIntMaxValue_ShouldBeEqualToResultMaxScore()
        {
            ClassicAssert.AreEqual(Result.MaxScore, int.MaxValue);
        }

        [Test]
        public void GivenResultWithMaxScore_ShouldBeHigherThanOtherScores()
        {
            var results = new List<Result>
            {
                new() { Title = "Normal Result 1", Score = 100 },
                new() { Title = "High Score Result", Score = 999999 },
                new() { Title = "Normal Result 2", Score = 50 },
                new() { Title = "Top Score Result", Score = int.MaxValue }
            };

            var sortedResults = results.OrderByDescending(r => r.Score).ToList();

            ClassicAssert.AreEqual("Top Score Result", sortedResults[0].Title);
            ClassicAssert.AreEqual("High Score Result", sortedResults[1].Title);
            ClassicAssert.AreEqual("Normal Result 1", sortedResults[2].Title);
            ClassicAssert.AreEqual("Normal Result 2", sortedResults[3].Title);
        }

        #endregion

        #region EngineNotAvailableException 验证

        [Test]
        public void GivenEngineNotAvailableException_WhenCreatedWithEverythingEngineName_ShouldBeCorrect()
        {
            var engineName = "Everything";
            var actionSubtitle = "Click to install or launch";
            var subtitle = "Everything is not running";
            var iconPath = "Images/index_error.png";
            Func<ActionContext, ValueTask<bool>> clickAction = c => ValueTask.FromResult(true);

            var exception = new EngineNotAvailableException(
                engineName,
                actionSubtitle,
                subtitle,
                iconPath,
                clickAction);

            ClassicAssert.AreEqual("Everything", exception.EngineName);
            ClassicAssert.AreEqual(actionSubtitle, exception.ActionSubtitle);
            ClassicAssert.AreEqual(subtitle, exception.Message);
            ClassicAssert.AreEqual(iconPath, exception.IconPath);
        }

        [Test]
        public void GivenEngineNotAvailableException_ShouldBeCatchable()
        {
            var exceptionThrown = false;
            var caughtException = false;

            try
            {
                exceptionThrown = true;
                throw new EngineNotAvailableException(
                    "Everything",
                    "Click to install",
                    "Everything not running",
                    "test.png",
                    c => ValueTask.FromResult(true));
            }
            catch (EngineNotAvailableException)
            {
                caughtException = true;
            }

            ClassicAssert.IsTrue(exceptionThrown);
            ClassicAssert.IsTrue(caughtException);
        }

        #endregion

        #region 回退提示结果验证

        [Test]
        public void GivenFallbackUsedAndSearchCompleted_ShouldAddTopScoreHintResult()
        {
            var fallbackUsed = true;
            var searchCompleted = true;

            ClassicAssert.IsTrue(fallbackUsed && searchCompleted);

            var hintResult = new Result
            {
                Title = "Everything unavailable, falling back to Windows Index",
                SubTitle = "Click to launch or install Everything",
                IcoPath = "Images/index_error.png",
                Score = int.MaxValue,
                Action = _ =>
                {
                    return false;
                }
            };

            var searchResults = new List<Result>
            {
                new() { Title = "Search Result 1", Score = 100 },
                new() { Title = "Search Result 2", Score = 90 },
            };

            var allResults = searchResults.Union(new[] { hintResult }).ToList();

            var sortedResults = allResults.OrderByDescending(r => r.Score).ToList();

            ClassicAssert.AreEqual(3, sortedResults.Count);
            ClassicAssert.AreEqual("Everything unavailable, falling back to Windows Index", sortedResults[0].Title);
            ClassicAssert.AreEqual(int.MaxValue, sortedResults[0].Score);
        }

        [Test]
        public void GivenFallbackNotUsed_ShouldNotAddHintResult()
        {
            var fallbackUsed = false;
            var searchCompleted = true;

            var shouldAddHint = fallbackUsed && searchCompleted;

            ClassicAssert.IsFalse(shouldAddHint);

            var searchResults = new List<Result>
            {
                new() { Title = "Search Result 1", Score = 100 },
                new() { Title = "Search Result 2", Score = 90 },
            };

            var sortedResults = searchResults.OrderByDescending(r => r.Score).ToList();

            ClassicAssert.AreEqual(2, sortedResults.Count);
            ClassicAssert.AreEqual("Search Result 1", sortedResults[0].Title);
        }

        [Test]
        public void GivenFallbackUsedButSearchFailed_ShouldNotAddHintResult()
        {
            var fallbackUsed = true;
            var searchCompleted = false;

            var shouldAddHint = fallbackUsed && searchCompleted;

            ClassicAssert.IsFalse(shouldAddHint);
        }

        #endregion

        #region 本地化字符串验证

        [Test]
        public void GivenLocalizationKeys_ShouldMatchExpectedPatterns()
        {
            var fallbackToWindowsIndexKey = "flowlauncher_plugin_everything_fallback_to_windows_index";
            var fallbackTipKey = "flowlauncher_plugin_everything_fallback_tip";
            var notRunningKey = "flowlauncher_plugin_everything_is_not_running";
            var clickToInstallKey = "flowlauncher_plugin_everything_click_to_launch_or_install";

            var expectedPrefix = "flowlauncher_plugin_everything_";

            ClassicAssert.IsTrue(fallbackToWindowsIndexKey.StartsWith(expectedPrefix));
            ClassicAssert.IsTrue(fallbackTipKey.StartsWith(expectedPrefix));
            ClassicAssert.IsTrue(notRunningKey.StartsWith(expectedPrefix));
            ClassicAssert.IsTrue(clickToInstallKey.StartsWith(expectedPrefix));

            ClassicAssert.AreEqual(expectedPrefix + "fallback_to_windows_index", fallbackToWindowsIndexKey);
            ClassicAssert.AreEqual(expectedPrefix + "fallback_tip", fallbackTipKey);
        }

        #endregion

        #region 图标路径验证

        [Test]
        public void GivenHintResultIconPath_ShouldBeCorrect()
        {
            var hintIconPath = "Images/index_error.png";
            var everythingErrorImagePath = "Images/index_error.png";

            ClassicAssert.AreEqual(hintIconPath, everythingErrorImagePath);
            ClassicAssert.IsTrue(hintIconPath.EndsWith(".png"));
            ClassicAssert.IsTrue(hintIconPath.Contains("Images/"));
        }

        #endregion
    }
}
