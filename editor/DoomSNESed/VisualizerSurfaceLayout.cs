using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using DrawingPoint = System.Drawing.Point;

namespace DoomSNESed
{
    // One static, premultiplied decoration layer per visible layout. Native
    // controls keep their own paint and hit-testing, including non-client edges.
    internal sealed class VisualizerSurfaceLayout : IDisposable
    {
        internal readonly Bitmap Artwork;
        internal readonly int[] Clips;
        readonly List<Rectangle> holes = new List<Rectangle>();

        internal VisualizerSurfaceLayout(Form owner, Action<Control> watch)
        {
            var client = owner.ClientRectangle;
            Artwork = new Bitmap(client.Width, client.Height, PixelFormat.Format32bppPArgb);
            try
            {
                using (var g = Graphics.FromImage(Artwork))
                using (var visible = new Region(client))
                {
                    g.Clear(Color.FromArgb(125, Theme.Panel));
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    Paint(g, owner, owner, client, watch);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    using (var clear = new SolidBrush(Color.Transparent))
                    {
                        foreach (Rectangle r in holes)
                        {
                            if (r.Width <= 0 || r.Height <= 0) continue;
                            g.FillRectangle(clear, r);
                            visible.Exclude(r);
                        }
                    }
                    using (var matrix = new Matrix())
                    {
                        var scans = visible.GetRegionScans(matrix);
                        Clips = new int[scans.Length * 4];
                        int n = 0;
                        foreach (var scan in scans)
                        {
                            Clips[n++] = (int)scan.Left;
                            Clips[n++] = (int)scan.Top;
                            Clips[n++] = (int)scan.Right;
                            Clips[n++] = (int)scan.Bottom;
                        }
                    }
                }
            }
            catch { Artwork.Dispose(); throw; }
        }

        // Used only by the diagnostic harness on demand, never by animation.
        internal Bitmap Preview(Bitmap plasma)
        {
            var result = new Bitmap(Artwork.Width, Artwork.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(result))
            {
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(plasma, new Rectangle(DrawingPoint.Empty, result.Size));
                g.DrawImageUnscaled(Artwork, 0, 0);
                g.CompositingMode = CompositingMode.SourceCopy;
                using (var clear = new SolidBrush(Color.Transparent))
                    foreach (var r in holes) g.FillRectangle(clear, r);
            }
            return result;
        }

        static Rectangle Client(Form owner, Control control)
        {
            return new Rectangle(owner.PointToClient(control.PointToScreen(DrawingPoint.Empty)), control.ClientSize);
        }

        void ExcludeFrame(Rectangle outer, Rectangle inner)
        {
            if (inner.Width <= 0 || inner.Height <= 0) { holes.Add(outer); return; }
            if (outer.Top < inner.Top) holes.Add(Rectangle.FromLTRB(outer.Left, outer.Top, outer.Right, inner.Top));
            if (inner.Bottom < outer.Bottom) holes.Add(Rectangle.FromLTRB(outer.Left, inner.Bottom, outer.Right, outer.Bottom));
            if (outer.Left < inner.Left) holes.Add(Rectangle.FromLTRB(outer.Left, inner.Top, inner.Left, inner.Bottom));
            if (inner.Right < outer.Right) holes.Add(Rectangle.FromLTRB(inner.Right, inner.Top, outer.Right, inner.Bottom));
        }

        void Paint(Graphics g, Form owner, Control control, Rectangle clip, Action<Control> watch)
        {
            watch(control);
            if (!control.Visible || !control.IsHandleCreated || control.Width <= 0 || control.Height <= 0) return;
            var bounds = control == owner ? clip :
                new Rectangle(owner.PointToClient(control.Parent.PointToScreen(control.Location)), control.Size);
            var rect = Rectangle.Intersect(bounds, clip);
            if (rect.Width <= 0 || rect.Height <= 0) return;
            var tabs = control as TabControl;
            if (tabs != null)
            {
                var page = tabs.SelectedTab;
                if (page == null || !page.IsHandleCreated) { holes.Add(rect); return; }
                var inside = Rectangle.Intersect(Client(owner, page), rect);
                ExcludeFrame(rect, inside);
                Paint(g, owner, page, inside, watch);
                return;
            }

            var label = control as Label;
            var banner = control as EditorBanner;
            if ((label != null && control.GetType() == typeof(Label) && label.Image == null) ||
                banner != null || control is VisualizerThemePreview)
            {
                var saved = g.Save();
                g.SetClip(rect, CombineMode.Intersect);
                g.TranslateTransform(bounds.Left, bounds.Top);
                if (banner != null) banner.PaintVisualizerContent(g);
                else if (label != null) DrawLabel(g, label);
                else using (var ink = new SolidBrush(Theme.Text))
                     using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                         g.DrawString(VisualizerThemePreview.Caption, control.Font, ink, control.ClientRectangle, format);
                g.Restore(saved);
                return;
            }

            if (control != owner && (VisualizerComposition.Protected(control) ||
                !(control is Panel || control is SplitContainer || control is TabPage)))
            {
                holes.Add(rect);
                return;
            }

            var client = Rectangle.Intersect(rect, Client(owner, control));
            ExcludeFrame(rect, client);
            if (client.Width <= 0 || client.Height <= 0) return;
            // Windows presents child zero in front of its siblings.
            for (int i = control.Controls.Count - 1; i >= 0; --i)
                Paint(g, owner, control.Controls[i], client, watch);
        }

        static void DrawLabel(Graphics g, Label label)
        {
            var pad = label.Padding;
            Rectangle text = new Rectangle(pad.Left, pad.Top, Math.Max(1, label.ClientSize.Width - pad.Horizontal),
                                           Math.Max(1, label.ClientSize.Height - pad.Vertical));
            var align = label.TextAlign;
            using (var brush = new SolidBrush(label.Enabled ? label.ForeColor : Theme.Muted))
            using (var format = new StringFormat())
            {
                if ((align & (ContentAlignment.TopRight | ContentAlignment.MiddleRight | ContentAlignment.BottomRight)) != 0)
                    format.Alignment = StringAlignment.Far;
                if ((align & (ContentAlignment.TopCenter | ContentAlignment.MiddleCenter | ContentAlignment.BottomCenter)) != 0)
                    format.Alignment = StringAlignment.Center;
                if ((align & (ContentAlignment.MiddleLeft | ContentAlignment.MiddleCenter | ContentAlignment.MiddleRight)) != 0)
                    format.LineAlignment = StringAlignment.Center;
                if ((align & (ContentAlignment.BottomLeft | ContentAlignment.BottomCenter | ContentAlignment.BottomRight)) != 0)
                    format.LineAlignment = StringAlignment.Far;
                if (label.UseMnemonic) format.HotkeyPrefix = System.Drawing.Text.HotkeyPrefix.Hide;
                if (label.AutoEllipsis) format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(label.Text, label.Font, brush, text, format);
            }
        }

        public void Dispose() { Artwork.Dispose(); }
    }
}
