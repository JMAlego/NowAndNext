namespace NowAndNext
{
    internal record DotLine(string Text, Color? Dot = null);

    internal class DotLabel : Label
    {
        private const int DotGap = 4;
        private const int Indent = 12;
        private List<DotLine> lines = new();

        private int DotSize => (int)(Font.Height * 0.6);

        public List<DotLine> Lines
        {
            get => lines;
            set
            {
                lines = value;
                Text = string.Join(Environment.NewLine, lines.Select(l => l.Text));
                Invalidate();
            }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = 0;
            foreach (DotLine line in lines)
            {
                width = Math.Max(width, TextRenderer.MeasureText(line.Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width);
            }
            return new Size(width + Indent + DotSize + DotGap, Math.Max(lines.Count, 1) * Font.Height);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int y = 0;
            foreach (DotLine line in lines)
            {
                // Lines without a dot (headers) are drawn flush left
                int x = 0;
                if (line.Dot is Color colour)
                {
                    using SolidBrush brush = new(colour);
                    e.Graphics.FillEllipse(brush, Indent, y + (Font.Height - DotSize) / 2, DotSize, DotSize);
                    x = Indent + DotSize + DotGap;
                }
                TextRenderer.DrawText(e.Graphics, line.Text, Font, new Point(x, y), ForeColor, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                y += Font.Height;
            }
        }
    }
}
