using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    [STATestClass]
    public class TestColumnLayoutChanged : WinFormsTestFixture
    {
        private sealed class LayoutList : ObjectListView {
            public void Reorder() {
                var args = new ColumnReorderedEventArgs(0, 1, this.Columns[0]);
                this.OnColumnReordered(args);
                if (!args.Cancel)
                    this.Columns[0].DisplayIndex = 1;
            }

            public void Track(bool begin) {
                // NMHEADER contains two pointers, a notification code, then the item index.
                var bytes = new byte[IntPtr.Size * 6];
                BitConverter.GetBytes(begin ? -326 : -327).CopyTo(bytes, 2 * IntPtr.Size);
                var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                try {
                    var message = Message.Create(this.Handle, 0x4e, IntPtr.Zero, handle.AddrOfPinnedObject());
                    this.HandleNotify(ref message);
                } finally {
                    handle.Free();
                }
            }
        }

        private sealed class MenuProbe : ContextMenuStrip {
            public void Toggle() {
                this.OnItemClicked(new ToolStripItemClickedEventArgs(this.Items[1]));
            }
        }

        private sealed class Chooser : ColumnSelectionForm {
            public void Accept(ObjectListView list, bool hide) {
                this.InitializeForm(list, View.Details);
                if (hide) {
                    var editor = this.Controls.Find("objectListView1", true).OfType<ObjectListView>().Single();
                    editor.UncheckObject(list.AllColumns[1]);
                }
                this.Apply(list, View.Details);
            }
        }

        private LayoutList CreateList() {
            var list = new LayoutList { View = View.Details, ShowGroups = false, AllowColumnReorder = true };
            list.AllColumns.Add(new OLVColumn("A", "A"));
            list.AllColumns.Add(new OLVColumn("B", "B"));
            list.RebuildColumns();
            mainForm.Controls.Add(list);
            return list;
        }

        [TestMethod]
        public void MenuRebuildsReportOnlyTheFinalChange() {
            using (var list = this.CreateList())
            using (var menu = new MenuProbe()) {
                list.SelectColumnsOnRightClickBehaviour = ObjectListViewBase.ColumnSelectBehaviour.InlineMenu;
                list.MakeColumnSelectMenu(menu);
                int calls = 0;
                list.ColumnLayoutChanged += (_, e) => calls++;
                menu.Toggle();
                menu.Toggle();
                menu.Toggle();
                Application.DoEvents();
                Assert.AreEqual(1, list.Columns.Count);
                Assert.AreEqual(1, calls);
            }
        }

        [TestMethod]
        public void ResizeNotifiesOnlyOnceAfterTracking() {
            using (var list = this.CreateList()) {
                int calls = 0;
                list.ColumnLayoutChanged += (_, e) => {
                    Assert.AreEqual(ColumnLayoutChange.Width, e.Changes);
                    calls++;
                };
                list.Columns[0].Width = 85;
                list.Track(true);
                list.Columns[0].Width = 95;
                list.Columns[0].Width = 105;
                Application.DoEvents();
                Assert.AreEqual(0, calls);
                list.Track(false);
                Application.DoEvents();
                list.Track(true);
                list.Track(false);
                Application.DoEvents();
                Assert.AreEqual(1, calls);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ReorderWaitsForFinalIndices(bool cancel) {
            using (var list = this.CreateList()) {
                int calls = 0;
                list.ColumnReordered += (_, e) => e.Cancel = cancel;
                list.ColumnLayoutChanged += (_, e) => {
                    Assert.AreEqual(ColumnLayoutChange.Order, e.Changes);
                    Assert.AreEqual(1, list.AllColumns[0].LastDisplayIndex);
                    calls++;
                };
                list.Reorder();
                Application.DoEvents();
                Assert.AreEqual(cancel ? 0 : 1, calls);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void VisibilityChangeCanSaveFinalLayout(bool dialog) {
            using (var list = this.CreateList())
            using (var menu = new MenuProbe()) {
                int calls = 0;
                byte[] saved = null;
                list.ColumnLayoutChanged += (_, e) => {
                    Assert.AreEqual(ColumnLayoutChange.Visibility, e.Changes);
                    Assert.AreEqual(1, list.Columns.Count);
                    saved = list.SaveState();
                    calls++;
                };
                if (dialog) {
                    using (var chooser = new Chooser())
                        chooser.Accept(list, false);
                    Assert.AreEqual(0, calls);
                    using (var chooser = new Chooser())
                        chooser.Accept(list, true);
                } else {
                    list.SelectColumnsOnRightClickBehaviour = ObjectListViewBase.ColumnSelectBehaviour.InlineMenu;
                    list.MakeColumnSelectMenu(menu);
                    menu.Toggle();
                }
                Application.DoEvents();
                Assert.AreEqual(1, calls);
                Assert.IsTrue(list.RestoreState(saved));
                Application.DoEvents();
                Assert.AreEqual(1, calls);
            }
        }
    }
}
