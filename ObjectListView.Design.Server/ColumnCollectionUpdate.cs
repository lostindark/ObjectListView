using System.Collections.Generic;
using System.Linq;

namespace BrightIdeasSoftware.Design
{
    internal static class ColumnCollectionUpdate
    {
        internal static void Apply(ObjectListViewBase list, IEnumerable<OLVColumn> columns) {
            OLVColumn[] ordered = columns.ToArray();
            // RebuildColumns restores saved display positions, including hidden columns.
            // An explicit edit replaces that saved order.
            if (!list.AllColumns.SequenceEqual(ordered)) {
                for (int i = 0; i < ordered.Length; i++)
                    ordered[i].LastDisplayIndex = i;
                list.AllColumns.Clear();
                list.AllColumns.AddRange(ordered);
            }
            list.RebuildColumns();
        }
    }
}
