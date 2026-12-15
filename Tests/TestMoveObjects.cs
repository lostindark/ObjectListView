using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BrightIdeasSoftware.Tests
{
    /// <summary>
    /// Runs the same MoveObjects scenarios against each kind of list.
    /// Rows are A B C D E (the first five people in PersonDb).
    /// </summary>
    public abstract class MoveObjectsFixture : WinFormsTestFixture
    {
        protected abstract ObjectListViewBase CreateList();

        private ObjectListViewBase list;
        private Person[] rows;

        [TestInitialize]
        public void InitMoveList() {
            this.list = this.CreateList();
            this.rows = PersonDb.All.Take(5).ToArray();
            this.list.SetObjects(this.rows);
        }

        private Person Row(char letter) {
            return this.rows[letter - 'A'];
        }

        private string Letter(object model) {
            int i = Array.IndexOf(this.rows, model);
            return i < 0 ? "?" : ((char)('A' + i)).ToString();
        }

        private string StoredOrder() {
            return string.Concat(this.list.ModelObjects.Cast<object>().Select(this.Letter));
        }

        private string DisplayedOrder() {
            var letters = new List<string>();
            for (int i = 0; i < this.list.GetItemCount(); i++)
            {
                letters.Add(this.Letter(this.list.GetItem(i).RowObject));
            }

            return string.Concat(letters);
        }

        private void MoveAndAssert(int index, string toMove, string expected) {
            this.list.MoveObjects(index, toMove.Select(this.Row).ToArray());
            Assert.AreEqual(expected, this.DisplayedOrder(), $"Displayed order after MoveObjects({index}, [{toMove}])");
            Assert.AreEqual(expected, this.StoredOrder(), $"Stored order after MoveObjects({index}, [{toMove}])");
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void CancelingEitherMoveEventLeavesRowsAndSelectionIntact(bool cancelRemoval) {
            int removals = 0;
            int additions = 0;
            this.list.SelectedModelObject = Row('B');
            this.list.ItemsRemoving += (_, e) => {
                removals++;
                e.Canceled = cancelRemoval;
            };
            this.list.ItemsAdding += (_, e) => {
                additions++;
                Assert.AreEqual(2, e.Index);
                Assert.AreEqual("ABCDE", this.DisplayedOrder());
                e.Canceled = !cancelRemoval;
            };
            this.MoveAndAssert(4, "AB", "ABCDE");
            Assert.AreEqual(1, removals);
            Assert.AreEqual(cancelRemoval ? 0 : 1, additions);
            Assert.AreSame(Row('B'), this.list.SelectedModelObject);
        }

        [TestMethod]
        [DataRow(true, false, false)]
        [DataRow(false, true, false)]
        [DataRow(false, false, false)]
        [DataRow(true, false, true)]
        [DataRow(false, true, true)]
        [DataRow(false, false, true)]
        public void ExternalDropChecksBothListsBeforeTransferring(bool cancelRemoval, bool cancelAddition, bool append) {
            using (ObjectListViewBase target = this.list.VirtualMode
                ? (ObjectListViewBase)new ObjectListView() : new FastObjectListView())
            using (var sink = new RearrangingDropSink(true)) {
                target.View = View.Details;
                target.ShowGroups = false;
                target.Columns.Add(new OLVColumn("Name", "Name"));
                mainForm.Controls.Add(target);
                target.SetObjects(new[] { PersonDb.All[5] });
                sink.ListView = target;
                int removals = 0;
                int additions = 0;
                this.list.ItemsRemoving += (_, e) => {
                    removals++;
                    e.Canceled = cancelRemoval;
                };
                target.ItemsAdding += (_, e) => {
                    additions++;
                    e.Canceled = cancelAddition;
                };
                var args = new ModelDropEventArgs {
                    DropTargetIndex = 0,
                    DropTargetLocation = append ? DropTargetLocation.Background : DropTargetLocation.AboveItem
                };
                typeof(ModelDropEventArgs).GetProperty(nameof(args.SourceListView)).SetValue(args, this.list);
                typeof(ModelDropEventArgs).GetProperty(nameof(args.SourceModels)).SetValue(args, new[] { Row('B') });
                sink.RearrangeModels(args);

                bool canceled = cancelRemoval || cancelAddition;
                Assert.AreEqual(1, removals);
                Assert.AreEqual(cancelRemoval ? 0 : 1, additions);
                Assert.AreEqual(canceled ? "ABCDE" : "ACDE", this.StoredOrder());
                Assert.AreEqual(canceled ? 1 : 2, target.GetItemCount());
                Assert.AreEqual(canceled ? -1 : append ? 1 : 0, target.IndexOf(Row('B')));
            }
        }

        [TestMethod]
        public void RejectsMissingAndExcessOccurrences() {
            this.MoveAndAssert(3, "BB", "ABCDE");
            this.list.MoveObjects(3, new[] { PersonDb.All[5] });
            Assert.AreEqual("ABCDE", this.StoredOrder());
            Assert.AreEqual("ABCDE", this.DisplayedOrder());
        }

        private sealed class ProtectedList : ObjectListView {
            public bool RemovalRequested { get; private set; }
            public override void RemoveObjects(System.Collections.IEnumerable models) {
                this.RemovalRequested = true;
            }
        }

        private sealed class IgnoringList : FastObjectListView {
            public override void AddObjects(System.Collections.IEnumerable models) { }
            public override void InsertObjects(int index, System.Collections.IEnumerable models) { }
        }

        private sealed class PartialList : ObjectListView {
            public override void AddObjects(System.Collections.IEnumerable models) {
                base.AddObjects((System.Collections.IEnumerable)models.Cast<object>().Take(1));
            }
        }

        [TestMethod]
        public void PartialDropRollsBackNewRowsWithoutRemovingSource() {
            using (var target = new PartialList()) {
                target.SetObjects(new[] { Row('A') });
                this.Drop(this.list, target, true, Row('B'), Row('C'));
                Assert.AreEqual("ABCDE", this.StoredOrder());
                Assert.AreEqual(1, target.GetItemCount());
                Assert.AreSame(Row('A'), target.GetModelAt(0));
            }
        }

        private void Drop(ObjectListViewBase source, ObjectListViewBase target, bool append, params Person[] models) {
            using (var sink = new RearrangingDropSink(true) { ListView = target }) {
                var args = new ModelDropEventArgs {
                    DropTargetIndex = 0,
                    DropTargetLocation = append ? DropTargetLocation.Background : DropTargetLocation.AboveItem
                };
                typeof(ModelDropEventArgs).GetProperty(nameof(args.SourceListView)).SetValue(args, source);
                typeof(ModelDropEventArgs).GetProperty(nameof(args.SourceModels)).SetValue(args,
                    models.Length == 0 ? new[] { Row('B') } : models);
                sink.RearrangeModels(args);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void IgnoredDropNeverDeletesSource(bool append) {
            using (var target = new VirtualObjectListView()) {
                this.Drop(this.list, target, append);
                Assert.AreEqual("ABCDE", this.StoredOrder());
            }
            using (var target = new IgnoringList()) {
                target.SetObjects(new[] { Row('B') });
                this.Drop(this.list, target, append);
                Assert.AreEqual("ABCDE", this.StoredOrder());
                Assert.AreEqual(1, target.GetItemCount());
            }
        }

        [TestMethod]
        public void DropRespectsSourceRemovalOverride() {
            using (var source = new ProtectedList()) {
                source.SetObjects(this.rows);
                this.list.SetObjects(new[] { Row('A') });
                this.Drop(source, this.list, true);
                Assert.IsTrue(source.RemovalRequested);
                Assert.AreEqual(5, source.GetItemCount());
                Assert.AreEqual("A", this.StoredOrder());
            }
        }

        [TestMethod]
        public void PartialInsertionPayloadDoesNotDeleteRemainingRows() {
            this.list.ItemsAdding += (_, e) => e.ObjectsToAdd = new[] { Row('B'), null };
            this.MoveAndAssert(4, "AB", "ABCDE");
        }

        [TestMethod]
        [DataRow(0, "B", "ACDE", "BACDE")]
        [DataRow(2, "A", "CADE", "BCADE")]
        [DataRow(4, "A", "CDEA", "BCDEA")]
        [DataRow(2, "E", "ACED", "ABCED")]
        public void FilteredMovesResolveVisibleDestinationInSource(int index, string moved, string visible, string stored) {
            this.list.UseFiltering = true;
            this.list.ModelFilter = new ModelFilter(model => model != Row('B'));
            Assert.AreEqual("ACDE", this.DisplayedOrder());
            this.list.MoveObjects(index, moved.Select(this.Row).ToArray());
            Assert.AreEqual(visible, this.DisplayedOrder());
            Assert.AreEqual(stored, this.StoredOrder());
            this.list.ModelFilter = null;
            Assert.AreEqual(stored, this.DisplayedOrder());
        }

        [TestMethod]
        public void FilteredMoveCountsOnlyTheRequestedOccurrence() {
            this.list.SetObjects(new[] { Row('A'), Row('B'), Row('C'), Row('A'), Row('D'), Row('E') });
            this.list.UseFiltering = true;
            this.list.ModelFilter = new ModelFilter(model => model != Row('B'));
            this.list.MoveObjects(5, new[] { Row('A') });
            Assert.AreEqual("BCADEA", this.StoredOrder());
            Assert.AreEqual("CADEA", this.DisplayedOrder());
        }

        [TestMethod]
        public void EmptyInsertionPayloadDoesNotDeleteMovedRows() {
            this.list.ItemsAdding += (_, e) => e.ObjectsToAdd = null;
            this.MoveAndAssert(3, "A", "ABCDE");
        }

        [TestMethod]
        public void MoveSnapshotsLiveSourceBeforeRemoval() {
            this.list.MoveObjects(5, (System.Collections.ICollection)this.list.ModelObjects);
            Assert.AreEqual("ABCDE", this.StoredOrder());
            Assert.AreEqual("ABCDE", this.DisplayedOrder());
        }

        [TestMethod]
        public void MoveUsesApprovedBatchAndAdjustedDestinationOnce() {
            int additions = 0;
            this.list.ItemsRemoving += (_, e) => e.ObjectsToRemove = new[] { Row('B') };
            this.list.ItemsAdding += (_, e) => {
                additions++;
                Assert.AreEqual(3, e.Index);
                e.Index = 0;
            };
            this.MoveAndAssert(4, "AB", "BACDE");
            Assert.AreEqual(1, additions);
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void InsertionReportsAndHonorsEventIndex(bool append) {
            int calls = 0;
            this.list.ItemsAdding += (_, args) => {
                calls++;
                Assert.AreEqual(append ? 5 : 2, args.Index);
                args.Index = 1;
            };
            Person[] batch = { null, PersonDb.All[5], null };
            if (append)
                this.list.AddObjects(batch);
            else
                this.list.InsertObjects(2, batch);
            Assert.AreEqual(1, calls);
            Assert.AreEqual("A?BCDE", this.StoredOrder());
            Assert.AreEqual("A?BCDE", this.DisplayedOrder());
            Assert.AreEqual(1, this.list.IndexOf(batch[1]));
        }

        [TestMethod]
        [DataRow(0, "A")]
        [DataRow(1, "B")]
        [DataRow(2, "C")]
        [DataRow(4, "E")]
        public void Test_MoveObjects_ToCurrentPosition(int index, string toMove) {
            this.MoveAndAssert(index, toMove, "ABCDE");
        }

        [TestMethod]
        public void Test_MoveObjects_FirstObjectsToStart() {
            this.MoveAndAssert(0, "AB", "ABCDE");
        }

        [TestMethod]
        public void Test_MoveObjects_IncludingObjectAtTargetIndex() {
            this.MoveAndAssert(2, "CA", "BCADE");
        }

        [TestMethod]
        public void Test_MoveObjects_Forward() {
            this.MoveAndAssert(3, "A", "BCADE");
        }

        [TestMethod]
        [DataRow(2, "AB", "ABCDE")]
        [DataRow(3, "ABC", "ABCDE")]
        [DataRow(4, "ABC", "DABCE")]
        [DataRow(2, "BA", "BACDE")]
        public void Test_MoveObjects_MultipleObjectsForward(int index, string toMove, string expected) {
            this.MoveAndAssert(index, toMove, expected);
        }

        [TestMethod]
        public void Test_MoveObjects_Backward() {
            this.MoveAndAssert(1, "D", "ADBCE");
        }
    }

    [STATestClass]
    public class TestOlvMoveObjects : MoveObjectsFixture
    {
        protected override ObjectListViewBase CreateList() {
            return mainForm.objectListView1;
        }
    }

    [STATestClass]
    public class TestFastOlvMoveObjects : MoveObjectsFixture
    {
        [TestMethod]
        public void MoveRetainsSelectedFastModels() {
            var list = mainForm.fastObjectListView1;
            list.SelectedObjects = new object[] { PersonDb.All[0], PersonDb.All[2] };
            list.MoveObjects(4, new[] { PersonDb.All[0] });
            CollectionAssert.AreEqual(new[] { PersonDb.All[2], PersonDb.All[0] }, list.SelectedModelObjects);
        }

        protected override ObjectListViewBase CreateList() {
            return mainForm.fastObjectListView1;
        }
    }

    [STATestClass]
    public class TestTypedOlvMoveObjects : MoveObjectsFixture
    {
        protected override ObjectListViewBase CreateList() {
            var typed = new TypedObjectListView<Person> { View = View.Details, ShowGroups = false };
            typed.Columns.Add(new OLVColumn("Name", "Name"));
            typed.Columns.Add(new OLVColumn("Occupation", "Occupation"));
            mainForm.Controls.Add(typed);
            typed.CreateControl();
            return typed;
        }
    }
}
