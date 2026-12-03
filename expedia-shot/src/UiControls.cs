using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ExpediaShot
{
    internal static class UiTheme
    {
        internal static DateTime Today { get { return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "China Standard Time").Date; } }
        internal static readonly Color Canvas = Color.FromArgb(249, 248, 242);
        internal static readonly Color Paper = Color.FromArgb(255, 254, 249);
        internal static readonly Color Lemon = Color.FromArgb(225, 240, 171);
        internal static readonly Color Forest = Color.FromArgb(28, 65, 49);
        internal static readonly Color Muted = Color.FromArgb(108, 121, 108);
        internal static readonly Color Line = Color.FromArgb(222, 228, 211);
        internal static readonly Color Soft = Color.FromArgb(246, 247, 234);

        internal static GraphicsPath Round(RectangleF bounds, float radius)
        {
            float d = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class DetailTextBox : TextBox
    {
        internal DetailTextBox() { Multiline = true; ReadOnly = true; WordWrap = true; ScrollBars = ScrollBars.Vertical; }
        public override string Text
        {
            get { return base.Text; }
            set { base.Text = (value ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n"); }
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        internal Color SurfaceColor = UiTheme.Paper;
        internal Color BorderColor = UiTheme.Line;
        internal int Radius = 20;
        internal RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent == null ? UiTheme.Canvas : Parent.BackColor);
            if (Width < 2 || Height < 2) return;
            using (var path = UiTheme.Round(new RectangleF(0.5F, 0.5F, Width - 1F, Height - 1F), Radius))
            using (var brush = new SolidBrush(SurfaceColor))
            using (var pen = new Pen(BorderColor, 1F))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    internal sealed class RoundedButton : Button
    {
        internal bool Primary;
        private bool hovering;
        internal RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
            BackColor = UiTheme.Paper;
        }
        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color backdrop = Parent == null ? UiTheme.Paper : Parent.BackColor;
            if (backdrop == Color.Transparent) backdrop = UiTheme.Paper;
            e.Graphics.Clear(backdrop);
            Color fill = !Enabled ? UiTheme.Soft : Primary ? (hovering ? Color.FromArgb(42, 84, 65) : UiTheme.Forest) : (hovering ? UiTheme.Lemon : UiTheme.Paper);
            Color ink = !Enabled ? Color.FromArgb(158, 168, 150) : Primary ? UiTheme.Paper : UiTheme.Forest;
            using (var path = UiTheme.Round(new RectangleF(0.5F, 0.5F, Width - 1F, Height - 1F), 12))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Primary && Enabled ? fill : UiTheme.Line))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, new Rectangle(5, 5, Width - 10, Height - 10), ink, fill);
        }
    }
}
