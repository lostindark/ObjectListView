using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using BrightIdeasSoftware.Design;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    [TestClass]
    public class TestPrinterEditorState
    {
        [TestMethod]
        public void ClearingDesignerDataClearsDrawingResources() {
            using (var format = new BlockFormat {
                TextBrushData = new SolidBrushData(),
                BackgroundBrushData = new SolidBrushData(),
                AllBorderPenData = new PenData()
            })
            using (format.TextBrush)
            using (format.BackgroundBrush)
            using (format.GetBorderPen(Sides.Left))
            using (format.GetBorderPen(Sides.Right))
            using (format.GetBorderPen(Sides.Top))
            using (format.GetBorderPen(Sides.Bottom)) {
                format.TextBrushData = null;
                format.BackgroundBrushData = null;
                format.AllBorderPenData = null;
                Assert.IsNull(format.TextBrush);
                Assert.IsNull(format.BackgroundBrush);
                Assert.IsNull(format.GetBorderPen(Sides.Left));
                Assert.IsNull(format.GetBorderPen(Sides.Right));
                Assert.IsNull(format.GetBorderPen(Sides.Top));
                Assert.IsNull(format.GetBorderPen(Sides.Bottom));
            }
        }

        private sealed class CustomPenData : PenData { }
        private sealed class CustomBrushData : SolidBrushData { }

        [TestMethod]
        public void Test_PrinterEditorTransport_RejectsUnsupportedTypesWithoutLosingCustomState() {
            Assert.ThrowsExactly<NotSupportedException>(() => PrinterEditorState.Encode(new CustomPenData(), true));
            Assert.ThrowsExactly<NotSupportedException>(() => PrinterEditorState.Encode(new CustomBrushData(), false));
            Assert.ThrowsExactly<NotSupportedException>(() =>
                PrinterEditorState.Encode(new PenData(new TextureBrushData()), true));
        }

        [TestMethod]
        public void Test_PrinterEditorTransport_ClonesPenWithoutChangingOriginal() {
            var original = new PenData(new SolidBrushData { Color = Color.CornflowerBlue, Alpha = 123 }) {
                Width = 2.5f, StartCap = LineCap.Round, EndCap = LineCap.ArrowAnchor,
                DashCap = DashCap.Triangle, DashStyle = DashStyle.DashDot, LineJoin = LineJoin.Bevel
            };
            var copy = (PenData)PrinterEditorState.Decode(PrinterEditorState.Encode(original, true), true);
            Assert.AreEqual(original.Width, copy.Width);
            Assert.AreEqual(original.StartCap, copy.StartCap);
            Assert.AreEqual(original.EndCap, copy.EndCap);
            Assert.AreEqual(original.DashCap, copy.DashCap);
            Assert.AreEqual(original.DashStyle, copy.DashStyle);
            Assert.AreEqual(original.LineJoin, copy.LineJoin);
            var brush = (SolidBrushData)copy.Brush;
            Assert.AreEqual(Color.CornflowerBlue, brush.Color);
            Assert.AreEqual(123, brush.Alpha);
            brush.Color = Color.Red;
            Assert.AreEqual(Color.CornflowerBlue, ((SolidBrushData)original.Brush).Color);
        }

        [TestMethod]
        public void Test_PrinterEditorTransport_GradientHatchAndNull() {
            var gradient = new LinearGradientBrushData {
                FromColor = Color.FromArgb(32, 45, 67, 89), ToColor = Color.Empty,
                GradientMode = LinearGradientMode.BackwardDiagonal
            };
            var copy = (LinearGradientBrushData)PrinterEditorState.Decode(PrinterEditorState.Encode(gradient, false), false);
            Assert.AreEqual(gradient.FromColor, copy.FromColor);
            Assert.AreEqual(gradient.ToColor, copy.ToColor);
            Assert.AreEqual(gradient.GradientMode, copy.GradientMode);
            var hatch = new HatchBrushData {
                ForegroundColor = Color.Aqua, BackgroundColor = Color.Transparent, HatchStyle = HatchStyle.DiagonalCross
            };
            var hatchCopy = (HatchBrushData)PrinterEditorState.Decode(PrinterEditorState.Encode(hatch, false), false);
            Assert.AreEqual(hatch.ForegroundColor, hatchCopy.ForegroundColor);
            Assert.AreEqual(hatch.BackgroundColor, hatchCopy.BackgroundColor);
            Assert.AreEqual(hatch.HatchStyle, hatchCopy.HatchStyle);
            Assert.IsNull(PrinterEditorState.Decode(PrinterEditorState.Encode(null, true), true));
            Assert.IsNull(PrinterEditorState.Decode(PrinterEditorState.Encode(null, false), false));
        }
    }

    [STATestClass]
    public class TestPrinterRows : WinFormsTestFixture
    {
        private static readonly string[] GroupRows = { "B", "A", "C" };

        private sealed class GroupPrinter : ListViewPrinter {
            public void CheckRows(ObjectListViewBase list, string expected, int firstHeader) {
                this.ListView = list;
                this.OnBeginPrint(new System.Drawing.Printing.PrintEventArgs());
                Assert.IsTrue(this.IsShowingGroups);
                Assert.AreEqual(expected.Length, this.GetRowCount(list));
                for (int i = 0; i < expected.Length; i++) {
                    Assert.AreEqual(expected[i].ToString(), this.GetRow(list, i).Text);
                    Assert.AreEqual(i - firstHeader, this.GetGroupAtPosition(i));
                }
            }
        }

        [TestMethod]
        [DataRow(false, true, "ABC", 1)]
        [DataRow(true, false, "ABC", 0)]
        [DataRow(true, true, "BC", 0)]
        public void GroupedPrinterFollowsDisplayRows(bool fast, bool omitFirst, string expected, int firstHeader) {
            using (ObjectListViewBase list = fast ? (ObjectListViewBase)new FastObjectListView() : new ObjectListView())
            using (var printer = new GroupPrinter()) {
                list.View = View.Details;
                list.ShowGroups = false;
                var column = new OLVColumn("Name", "") { AspectGetter = model => model };
                list.AllColumns.Add(column);
                list.Columns.Add(column);
                mainForm.Controls.Add(list);
                list.SetObjects(GroupRows);
                list.ShowGroups = true;
                list.Grouping = GroupingConfiguration.Fixed(column, SortOrder.Ascending);
                if (omitFirst)
                    list.AboutToCreateGroups += (_, args) => args.Groups.RemoveAt(0);
                list.BuildGroups();
                printer.CheckRows(list, expected, firstHeader);
            }
        }

        private sealed class RowAccessPrinter : ListViewPrinterBase
        {
            public ListViewItem ReadRow(ListView list, int index) {
                return this.GetRow(list, index);
            }
        }

        [TestMethod]
        public void Test_BasePrinter_RejectsVirtualRowsButReadsNormalRows() {
            using (var printer = new RowAccessPrinter())
            using (var list = new ListView { ShowGroups = false }) {
                ListViewItem item = list.Items.Add("normal row");
                Assert.AreSame(item, printer.ReadRow(list, 0));
                list.Items.Clear();
                list.VirtualMode = true;
                list.VirtualListSize = 1;

                Assert.ThrowsExactly<NotSupportedException>(() => printer.ReadRow(list, 0));
            }
        }
    }
}
