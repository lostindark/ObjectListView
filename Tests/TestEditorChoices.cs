using System;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    [STATestClass]
    public class TestEditorChoices : WinFormsTestFixture
    {
        private static readonly string[] Choices = { "Open", "Done" };
        private static readonly string[] Rows = { "row" };

        private Control Start(ObjectListViewBase list, OLVColumn column, object value, Action<object> save) {
            list.View = View.Details;
            list.ShowGroups = false;
            column.AspectGetter = _ => value;
            column.AspectPutter = (_, result) => save(result);
            list.AllColumns.Add(column);
            list.Columns.Add(column);
            mainForm.Controls.Add(list);
            list.SetObjects(Rows);
            Control editor = null;
            list.CellEditStarting += (_, e) => editor = e.Control;
            list.StartCellEdit(list.GetItem(0), 0);
            return editor;
        }

        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        public void FixedChoicesCommitThroughNormalEditing(int kind) {
            ObjectListViewBase list = kind == 0 ? (ObjectListViewBase)new ObjectListView() :
                kind == 1 ? (ObjectListViewBase)new FastObjectListView() : new TreeListView();
            object saved = null;
            var column = new OLVColumn("Status", "") { EditorChoices = Choices };
            var editor = (ComboBox)this.Start(list, column, "Done", value => saved = value);
            Assert.AreEqual(ComboBoxStyle.DropDownList, editor.DropDownStyle);
            Assert.AreEqual(1, editor.SelectedIndex);
            editor.SelectedIndex = 0;
            Assert.IsNull(saved);
            list.FinishCellEdit();
            Assert.AreEqual("Open", saved);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void TypedChoicesUseRowAndReturnKeys(bool cancel) {
            using (var list = new TypedObjectListView<string>()) {
                object saved = null;
                var column = new OLVColumn("Rating", "");
                new TypedColumn<string>(column).EditorChoicesGetter = row => new[] {
                    new ComboBoxItem(1, row), new ComboBoxItem(2, "Second")
                };
                var editor = (ComboBox)this.Start(list, column, 1, value => saved = value);
                Assert.AreEqual("row", editor.Text);
                editor.SelectedIndex = 1;
                if (cancel) {
                    list.CancelCellEdit();
                    Assert.IsNull(saved);
                } else {
                    list.FinishCellEdit();
                    Assert.AreEqual(2, saved);
                }
            }
        }

        [TestMethod]
        [DataRow(false, "Unlisted")]
        [DataRow(true, "New")]
        public void UnlistedValuesSurviveUntilEdited(bool freeText, string expected) {
            using (var list = new ObjectListView()) {
                object saved = null;
                var column = new OLVColumn("Status", "") {
                    EditorChoices = Choices, EditorChoicesGetter = _ => null, EditorAllowsFreeText = freeText
                };
                var editor = (ComboBox)this.Start(list, column, "Unlisted", value => saved = value);
                if (freeText) {
                    Assert.AreEqual("Unlisted", editor.Text);
                    editor.Text = "New";
                }
                list.FinishCellEdit();
                Assert.AreEqual(expected, saved);
            }
        }

        [TestMethod]
        [DataRow("Open")]
        [DataRow(null)]
        public void MatchingLabelDoesNotChangeUnlistedKey(string current) {
            using (var list = new ObjectListView()) {
                object saved = "sentinel";
                var column = new OLVColumn("Status", "") {
                    EditorChoices = new[] { new ComboBoxItem("O", "Open"), new ComboBoxItem("D", "Done") },
                    EditorAllowsFreeText = true
                };
                this.Start(list, column, current, value => saved = value);
                list.FinishCellEdit();
                Assert.AreEqual(current, saved);
            }
        }

        [TestMethod]
        public void ExplicitCreatorWinsOverChoices() {
            using (var list = new ObjectListView()) {
                var column = new OLVColumn("Status", "") {
                    EditorChoices = Choices, EditorCreator = (_, __, ___) => new TextBox()
                };
                Assert.IsInstanceOfType<TextBox>(this.Start(list, column, "Open", _ => { }));
                list.CancelCellEdit();
            }
        }
    }
}
