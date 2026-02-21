namespace ShifterDebouncer;

/// <summary>
/// Custom panel that renders each game-device axis as a horizontal progress bar.
/// Bidirectional axes (sticks) fill from the centre; values range from -1 to +1.
/// Unidirectional axes (triggers) show their 0–1 value filling from the centre rightward.
/// </summary>
public sealed class AxesPanel : Panel
{
    // ── State ──────────────────────────────────────────────────────────────────
    private (string Name, float Value)[] _axes = [];

    // ── Layout constants ───────────────────────────────────────────────────────
    private const int RowH    = 46;   // height per axis row
    private const int LabelW  = 76;   // width reserved for the axis name
    private const int Pad     = 12;   // panel edge padding
    private const int BarH    = 24;   // bar height

    // ── Fonts ──────────────────────────────────────────────────────────────────
    private readonly Font _labelFont = new("Segoe UI", 9f);
    private readonly Font _valueFont = new("Segoe UI", 7.5f);

    public AxesPanel()
    {
        DoubleBuffered = true;
        BackColor      = Color.FromArgb(28, 28, 30);
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    public void UpdateState((string Name, float Value)[] axes)
    {
        _axes = axes;
        RecalcHeight();
        Invalidate();
    }

    /// <summary>Recalculates required height based on axis count.</summary>
    public void RecalcHeight()
    {
        Height = Math.Max(Pad * 2, _axes.Length * RowH + Pad * 2);
    }

    // ── Layout ─────────────────────────────────────────────────────────────────

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Invalidate();
    }

    // ── Rendering ─────────────────────────────────────────────────────────────

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_axes.Length == 0) return;

        var g = e.Graphics;
        g.SmoothingMode     = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int barX = LabelW + Pad;
        int barW = Width - barX - Pad;
        if (barW < 4) return;

        using var lblBrush  = new SolidBrush(Color.FromArgb(200, 200, 205));
        using var bgBrush   = new SolidBrush(Color.FromArgb(45, 45, 50));
        using var fillBrush = new SolidBrush(Color.FromArgb(30, 170, 220));
        using var valBrush  = new SolidBrush(Color.FromArgb(210, 225, 230));
        using var divPen    = new Pen(Color.FromArgb(90, 90, 95), 1f);
        using var borderPen = new Pen(Color.FromArgb(70, 70, 75), 1f);

        for (int i = 0; i < _axes.Length; i++)
        {
            var (name, val) = _axes[i];
            int y    = Pad + i * RowH;
            int barY = y + (RowH - BarH) / 2;
            int cx   = barX + barW / 2;

            // ── Axis name label ──────────────────────────────────────────────
            g.DrawString(name, _labelFont, lblBrush,
                Pad, y + (RowH - _labelFont.Height) / 2f);

            // ── Background bar ───────────────────────────────────────────────
            var bgRect = new Rectangle(barX, barY, barW, BarH);
            g.FillRectangle(bgBrush, bgRect);
            g.DrawRectangle(borderPen, bgRect);

            // ── Coloured fill (from centre outward) ──────────────────────────
            if (val >= 0f)
            {
                int fw = (int)(val * (barW / 2f));
                if (fw > 0)
                    g.FillRectangle(fillBrush, cx, barY, fw, BarH);
            }
            else
            {
                int fw = (int)(-val * (barW / 2f));
                if (fw > 0)
                    g.FillRectangle(fillBrush, cx - fw, barY, fw, BarH);
            }

            // ── Centre divider ───────────────────────────────────────────────
            g.DrawLine(divPen, cx, barY, cx, barY + BarH);

            // ── Numeric value ────────────────────────────────────────────────
            string valStr = val.ToString("F2");
            var    vsz    = g.MeasureString(valStr, _valueFont);
            g.DrawString(valStr, _valueFont, valBrush,
                barX + (barW - vsz.Width) / 2f,
                barY + (BarH - vsz.Height) / 2f);
        }
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _labelFont.Dispose();
            _valueFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
