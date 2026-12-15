using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    [STATestClass]
    public class TestAnimatedDecoration : WinFormsTestFixture
    {
        [TestMethod]
        public void LoopSurvivesRestartAndStopsWhenListCloses() {
            using (var list = new ObjectListView())
            using (var decoration = new AnimatedDecoration(list)) {
                mainForm.Controls.Add(list);
                var animation = decoration.Animation;
                animation.Interval = 60000;
                animation.Repeat = Repeat.Loop;
                animation.Start();
                animation.Tick();
                Assert.IsTrue(animation.Running);
                Assert.IsTrue(list.HasDecoration(decoration));
                animation.Stop();
                Assert.IsFalse(list.HasDecoration(decoration));
                animation.Start();
                list.Dispose();
                Assert.IsFalse(animation.Running);
                Assert.ThrowsExactly<ObjectDisposedException>(animation.Start);
            }
        }

        [TestMethod]
        public void SingleRunReleasesDecorationWhenComplete() {
            using (var decoration = new AnimatedDecoration(mainForm.objectListView1)) {
                var animation = decoration.Animation;
                animation.Interval = 60000;
                animation.Start();
                animation.Tick();
                Assert.IsFalse(mainForm.objectListView1.HasDecoration(decoration));
                Assert.ThrowsExactly<ObjectDisposedException>(animation.Start);
            }
        }
    }
}
