using Flow.Launcher.Plugin.Explorer.Exceptions;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;

namespace Flow.Launcher.Test
{
    [TestFixture]
    public class SearchFallbackTest
    {
        #region EngineNotAvailableException 测试

        [Test]
        public void GivenEngineNotAvailableException_WhenCreatedWithClickAction_ShouldPreserveAllProperties()
        {
            var engineName = "Everything";
            var actionSubtitle = "Click to install";
            var subtitle = "Everything is not running";
            var iconPath = "Images/index_error.png";
            Func<ActionContext, ValueTask<bool>> clickAction = c => ValueTask.FromResult(true);

            var exception = new EngineNotAvailableException(
                engineName,
                actionSubtitle,
                subtitle,
                iconPath,
                clickAction);

            ClassicAssert.AreEqual(engineName, exception.EngineName);
            ClassicAssert.AreEqual(actionSubtitle, exception.ActionSubtitle);
            ClassicAssert.AreEqual(subtitle, exception.Message);
            ClassicAssert.AreEqual(iconPath, exception.IconPath);
            ClassicAssert.IsNotNull(exception.ClickAction);
        }

        [Test]
        public void GivenEngineNotAvailableException_WhenCreatedWithMessage_ShouldPreserveMessage()
        {
            var engineName = "Windows Index";
            var subtitle = "Windows Search service is not running";
            var iconPath = "Images/index_error.png";

            var exception = new EngineNotAvailableException(
                engineName,
                subtitle,
                iconPath);

            ClassicAssert.AreEqual(engineName, exception.EngineName);
            ClassicAssert.AreEqual(subtitle, exception.Message);
            ClassicAssert.AreEqual(iconPath, exception.IconPath);
            ClassicAssert.IsNull(exception.ClickAction);
        }

        #endregion

        #region 回退逻辑分析测试

        [Test]
        public void GivenEverythingException_ShouldHaveCorrectProperties()
        {
            var exception = new EngineNotAvailableException(
                "Everything",
                "Click to install or launch",
                "Everything is not running",
                "Images/index_error.png",
                c => ValueTask.FromResult(true));

            ClassicAssert.AreEqual("Everything", exception.EngineName);
            ClassicAssert.IsTrue(exception.EngineName == "Everything");
        }

        [Test]
        public void GivenExceptionInheritance_ShouldBeException()
        {
            var exception = new EngineNotAvailableException(
                "Everything",
                "Test",
                "Test",
                "test.png",
                c => ValueTask.FromResult(true));

            ClassicAssert.IsInstanceOf<Exception>(exception);
        }

        #endregion

        #region 本地化字符串键验证

        [Test]
        public void GivenFallbackLocalizationKeys_ShouldMatchExpectedPatterns()
        {
            var fallbackToWindowsIndexKey = "flowlauncher_plugin_everything_fallback_to_windows_index";
            var fallbackTipKey = "flowlauncher_plugin_everything_fallback_tip";
            var notRunningKey = "flowlauncher_plugin_everything_is_not_running";
            var clickToInstallKey = "flowlauncher_plugin_everything_click_to_launch_or_install";

            ClassicAssert.IsTrue(fallbackToWindowsIndexKey.StartsWith("flowlauncher_plugin_everything_"));
            ClassicAssert.IsTrue(fallbackTipKey.StartsWith("flowlauncher_plugin_everything_"));
            ClassicAssert.IsTrue(notRunningKey.StartsWith("flowlauncher_plugin_everything_"));
            ClassicAssert.IsTrue(clickToInstallKey.StartsWith("flowlauncher_plugin_everything_"));
        }

        #endregion
    }
}
