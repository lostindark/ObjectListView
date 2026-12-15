using System.Globalization;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests {
    [STATestClass]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The fixture form disposes the list and its editor.")]
    public class TestFloatingPointEditing : WinFormsTestFixture {
        private ObjectListView list;
        private Control editor;
        private object saved;

        private void Start(object value) {
            list = new ObjectListView { View = View.Details, ShowGroups = false };
            var column = new OLVColumn("Value", "") {
                AspectGetter = _ => value,
                AspectPutter = (_, result) => saved = result
            };
            list.AllColumns.Add(column);
            list.Columns.Add(column);
            mainForm.Controls.Add(list);
            list.SetObjects(new[] { value });
            list.CellEditStarting += (_, e) => editor = e.Control;
            list.StartCellEdit(list.GetItem(0), 0);
        }

        [TestMethod]
        [DataRow(10000000d)]
        [DataRow(-10000000d)]
        [DataRow(1.3e201)]
        [DataRow(1e-50)]
        [DataRow(1.2345678901234567)]
        [DataRow(double.MaxValue)]
        [DataRow(double.Epsilon)]
        public void AcceptingUnchangedDoublePreservesExactValue(double value) {
            Start(value);
            list.FinishCellEdit();
            Assert.AreEqual(value, saved);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ScientificNotationUsesCurrentCultureAndModelType(bool singlePrecision) {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                Start(singlePrecision ? (object)1.25f : 1.25d);
                Assert.AreEqual("1,25", editor.Text);
                editor.Text = singlePrecision ? "1,5e20" : "1,5e200";
                Assert.IsTrue(list.PossibleFinishCellEditing());
                Assert.AreEqual(singlePrecision ? (object)1.5e20f : 1.5e200d, saved);
            } finally {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [TestMethod]
        [DataRow(true, "1e-60")]
        [DataRow(false, "-1e-500")]
        public void UnderflowDoesNotOverwriteModelButExplicitZeroIsValid(bool singlePrecision, string text) {
            Start(singlePrecision ? (object)1f : 1d);
            editor.Text = text;
            Assert.IsFalse(list.PossibleFinishCellEditing());
            Assert.IsNull(saved);
            editor.Text = "-0e-60";
            Assert.IsTrue(list.PossibleFinishCellEditing());
            Assert.AreEqual(singlePrecision ? (object)0f : 0d, saved);
        }

        [TestMethod]
        [DataRow("invalid")]
        [DataRow("1e-500")]
        [DataRow("1e500")]
        public void InvalidInputNeverWritesToModel(string text) {
            Start(1.5d);
            editor.Text = text;
            Assert.IsFalse(list.PossibleFinishCellEditing());
            Assert.IsTrue(list.IsCellEditing);
            list.FinishCellEdit();
            Assert.IsNull(saved);
        }
    }
}
