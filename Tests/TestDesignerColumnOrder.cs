using System.Windows.Forms;
using BrightIdeasSoftware.Design;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    [STATestClass]
    public class TestDesignerColumnOrder : WinFormsTestFixture
    {
        [TestMethod]
        public void EditorReplacesSavedPositionsIncludingHiddenColumns() {
            using (var list = new ObjectListView { View = View.Details, ShowGroups = false }) {
                mainForm.Controls.Add(list);
                var a = new OLVColumn("A", "A");
                var b = new OLVColumn("B", "B");
                var c = new OLVColumn("C", "C");
                list.AllColumns.AddRange(new[] { a, b, c });
                list.RebuildColumns();
                b.IsVisible = false;
                ColumnCollectionUpdate.Apply(list, new[] { c, b, a });
                Assert.AreEqual(0, c.DisplayIndex);
                Assert.AreEqual(1, a.DisplayIndex);
                b.IsVisible = true;
                list.RebuildColumns();
                Assert.AreEqual(0, c.DisplayIndex);
                Assert.AreEqual(1, b.DisplayIndex);
                Assert.AreEqual(2, a.DisplayIndex);
            }
        }
    }
}
