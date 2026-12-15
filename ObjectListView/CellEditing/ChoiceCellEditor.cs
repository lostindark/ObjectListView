using System;
using System.Collections;
using System.Windows.Forms;

namespace BrightIdeasSoftware
{
    internal sealed class ChoiceCellEditor : ComboBox, IOlvEditor
    {
        private object original;
        private bool preserveUnlistedText;

        protected override void OnSelectionChangeCommitted(EventArgs e) {
            this.preserveUnlistedText = false;
            base.OnSelectionChangeCommitted(e);
        }

        protected override void OnTextUpdate(EventArgs e) {
            this.preserveUnlistedText = false;
            base.OnTextUpdate(e);
        }

        internal ChoiceCellEditor(IEnumerable choices, bool allowFreeText) {
            this.DropDownStyle = allowFreeText ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;
            foreach (object choice in choices)
                this.Items.Add(choice ?? new ComboBoxItem(null, string.Empty));
            ControlUtilities.AutoResizeDropDown(this);
        }

        private static object Key(object item) {
            return item is ComboBoxItem choice ? choice.Key : item;
        }

        object IOlvEditor.Value {
            get {
                // ComboBox.Text can select an item with a matching display label
                // even though the original string is not its key.
                if (this.preserveUnlistedText && String.Equals(this.Text, this.original as string, StringComparison.Ordinal))
                    return this.original;
                if (this.SelectedIndex >= 0)
                    return Key(this.SelectedItem);
                // An empty or filtered choice list must not erase an existing value.
                if (this.DropDownStyle == ComboBoxStyle.DropDownList ||
                    (this.original == null && this.Text.Length == 0))
                    return this.original;
                return this.Text;
            }
            set {
                this.original = value;
                this.preserveUnlistedText = false;
                for (int i = 0; i < this.Items.Count; i++) {
                    if (Object.Equals(Key(this.Items[i]), value)) {
                        this.SelectedIndex = i;
                        return;
                    }
                }
                this.SelectedIndex = -1;
                if (this.DropDownStyle == ComboBoxStyle.DropDown) {
                    this.preserveUnlistedText = value is string;
                    this.Text = value as string ?? string.Empty;
                }
            }
        }
    }
}
