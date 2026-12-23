using NUnit.Framework;
using RogueAI.EditorTools;

namespace RogueAI.Tests
{
    /// <summary>The Android store build must never go out with test ads or without its key.</summary>
    public class AndroidTests
    {
        const string App = "ca-app-pub-1111111111111111~2222222222", Unit = "ca-app-pub-1111111111111111/3333333333";

        [Test]
        public void StoreBuildNeedsItsOwnAdIdsAndAKey()
        {
            Assert.IsNull(AndroidBuild.Missing(App, Unit, true));
            Assert.IsNotNull(AndroidBuild.Missing("", Unit, true));
            Assert.IsNotNull(AndroidBuild.Missing("ca-app-pub-3940256099942544~3347511713", Unit, true), "Google's sample app");
            Assert.IsNotNull(AndroidBuild.Missing(App, "", true));
            Assert.IsNotNull(AndroidBuild.Missing(App, "ca-app-pub-3940256099942544/5224354917", true), "Google's sample unit");
            Assert.IsNotNull(AndroidBuild.Missing(App, Unit, false));
        }

        [Test]
        public void EveryAndroidLineIsInTheStringsTable()
        {
            foreach (string key in new[] { "settings.notify.blocked.android", "settings.rate.note", "settings.rate.note.android",
                "notify.channel.name", "notify.channel.about" })
                Assert.IsTrue(Strings.Has(key), key);
        }
    }
}
