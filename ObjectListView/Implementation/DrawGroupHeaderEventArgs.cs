using System;
using System.Drawing;

namespace BrightIdeasSoftware
{
    /// <summary>Styles or paints a group caption without changing the native group layout.</summary>
    public sealed class DrawGroupHeaderEventArgs : EventArgs
    {
        internal DrawGroupHeaderEventArgs(OLVGroup group, Graphics graphics, Rectangle bounds,
            Rectangle labelBounds, Color foreground, Color background) {
            this.Group = group;
            this.Graphics = graphics;
            this.Bounds = bounds;
            this.LabelBounds = labelBounds;
            this.Text = group.Header;
            this.ForeColor = foreground;
            this.BackColor = background;
            this.SeparatorColor = ObjectListViewTheme.Current.GroupHeaderSeparatorColor;
        }

        /// <summary>The group being painted.</summary>
        public OLVGroup Group { get; }
        /// <summary>Drawing context clipped to Bounds. Only valid during the event.</summary>
        public Graphics Graphics { get; }
        /// <summary>Caption and separator area, excluding native tasks and collapse controls.</summary>
        public Rectangle Bounds { get; }
        /// <summary>Original label area reserved by the native control.</summary>
        public Rectangle LabelBounds { get; }
        /// <summary>Caption to display for this paint pass.</summary>
        public string Text { get; set; }
        /// <summary>Caption text color.</summary>
        public Color ForeColor { get; set; }
        /// <summary>Caption background color.</summary>
        public Color BackColor { get; set; }
        /// <summary>Color of the line following the caption.</summary>
        public Color SeparatorColor { get; set; }
        /// <summary>Set to true after painting the caption to skip the default repaint.</summary>
        public bool Handled { get; set; }
    }
}
