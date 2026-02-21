namespace ShifterDebouncer;

/// <summary>
/// Custom panel that renders each game-device button as an illuminated circle.
/// <para>
/// Three visual states per button:
/// <list type="bullet">
///   <item>Normal – dark grey circle.</item>
///   <item>Pressed – green glow (physical device input).</item>
///   <item>Selected – amber/gold outer ring (user clicked to mark the button).</item>
/// </list>
/// </para>
/// </summary>
public sealed class ButtonsPanel : Panel
{
    // ── Runtime state (device input) ───────────────────────────────────────────
    private bool[]   _pressed = [];
    private string[] _labels  = [];

    // ── User selection state ───────────────────────────────────────────────────
    // SortedSet keeps indices ordered and guarantees O(log n) add/remove/contains.
    private readonly SortedSet<int> _selected = [];

    /// <summary>
    /// Ordered, read-only view of the currently selected button indices (0-based).
    /// This is the list that will be used later in the application.
    /// </summary>
    public IReadOnlyCollection<int> SelectedButtonIndices => _selected;

    /// <summary>Raised whenever the user clicks a button to add or remove it from the selection.</summary>
    public event EventHandler? SelectionChanged;

    // ── Layout constants ───────────────────────────────────────────────────────
    private const int BtnSize  = 58;   // circle diameter
    private const int Gap      = 10;   // gap between circles
    private const int Pad      = 12;   // panel edge padding
    private const int SelRing  = 4;    // extra pixels outside the circle for the selection ring

    // ── Fonts ──────────────────────────────────────────────────────────────────
    private readonly Font _fntLg = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _fntMd = new("Segoe UI",  9f, FontStyle.Bold);
    private readonly Font _fntSm = new("Segoe UI",  7f, FontStyle.Bold);

    public ButtonsPanel()
    {
        DoubleBuffered = true;
        BackColor      = Color.FromArgb(28, 28, 30);
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    public void UpdateState(bool[] pressed, string[] labels)
    {
        _pressed = pressed;
        _labels  = labels;
        RecalcHeight();
        Invalidate();
    }

    /// <summary>Removes all selected buttons.</summary>
    public void ClearSelection()
    {
        if (_selected.Count == 0) return;
        _selected.Clear();
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Recalculates required height given the current width and button count.</summary>
    public void RecalcHeight()
    {
        if (_pressed.Length == 0) { Height = Pad * 2; return; }
        int cols = Cols();
        int rows = (int)Math.Ceiling((double)_pressed.Length / cols);
        // Add SelRing to the outer padding so rings of the last row don't get clipped.
        Height = rows * (BtnSize + Gap) + Pad + SelRing;
    }

    // ── Layout helpers ─────────────────────────────────────────────────────────

    private int Cols() => Math.Max(1, (Width - Pad) / (BtnSize + Gap));

    /// <summary>
    /// Returns the index of the button circle that contains <paramref name="p"/>,
    /// or -1 if <paramref name="p"/> is in the empty space between buttons.
    /// </summary>
    private int HitTest(Point p)
    {
        if (_pressed.Length == 0) return -1;

        int cols = Cols();
        int r    = BtnSize / 2;

        for (int i = 0; i < _pressed.Length; i++)
        {
            int col = i % cols;
            int row = i / cols;
            int cx  = Pad + col * (BtnSize + Gap) + r;
            int cy  = Pad + row * (BtnSize + Gap) + r;

            int dx = p.X - cx;
            int dy = p.Y - cy;
            if (dx * dx + dy * dy <= r * r)
                return i;
        }
        return -1;
    }

    // ── Mouse interaction ──────────────────────────────────────────────────────

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;

        int idx = HitTest(e.Location);
        if (idx < 0) return;

        if (!_selected.Add(idx))   // Add returns false when the element already existed
            _selected.Remove(idx);

        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = HitTest(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Cursor = Cursors.Default;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        RecalcHeight();
        Invalidate();
    }

    // ── Rendering ─────────────────────────────────────────────────────────────

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_pressed.Length == 0) return;

        var g = e.Graphics;
        g.SmoothingMode     = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int cols = Cols();

        for (int i = 0; i < _pressed.Length; i++)
        {
            int col      = i % cols;
            int row      = i / cols;
            int x        = Pad + col * (BtnSize + Gap);
            int y        = Pad + row * (BtnSize + Gap);
            bool on      = _pressed[i];
            bool sel     = _selected.Contains(i);

            // ── Circle fill & border ─────────────────────────────────────────
            Color fill   = on  ? Color.FromArgb(55, 210, 55)   : Color.FromArgb(48, 48, 52);
            Color border = on  ? Color.FromArgb(110, 255, 110) : Color.FromArgb(75, 75, 80);
            Color text   = on  ? Color.White                    : Color.FromArgb(140, 140, 145);

            var rect = new RectangleF(x + 1.5f, y + 1.5f, BtnSize - 3, BtnSize - 3);

            using var fb = new SolidBrush(fill);
            using var bp = new Pen(border, on ? 2.5f : 1.5f);
            using var tb = new SolidBrush(text);

            g.FillEllipse(fb, rect);
            g.DrawEllipse(bp, rect);

            // ── Green glow when physically pressed ───────────────────────────
            if (on)
            {
                using var glowPen = new Pen(Color.FromArgb(60, 150, 255, 150), 4f);
                g.DrawEllipse(glowPen,
                    new RectangleF(x - 1f, y - 1f, BtnSize + 2, BtnSize + 2));
            }

            // ── Amber selection ring ──────────────────────────────────────────
            if (sel)
            {
                float rx = x - SelRing;
                float ry = y - SelRing;
                float rw = BtnSize + SelRing * 2;
                float rh = BtnSize + SelRing * 2;

                // Outer glow to make the ring pop
                using var glowSel = new Pen(Color.FromArgb(70, 255, 190, 0), 6f);
                g.DrawEllipse(glowSel, new RectangleF(rx - 1, ry - 1, rw + 2, rh + 2));

                // Sharp amber ring
                using var ringPen = new Pen(Color.FromArgb(255, 190, 0), 2.5f);
                g.DrawEllipse(ringPen, new RectangleF(rx, ry, rw, rh));
            }

            // ── Label ────────────────────────────────────────────────────────
            string label = i < _labels.Length ? _labels[i] : (i + 1).ToString();
            var font = label.Length <= 2 ? _fntLg
                     : label.Length <= 4 ? _fntMd
                     : _fntSm;

            var sz = g.MeasureString(label, font);
            g.DrawString(label, font, tb,
                x + (BtnSize - sz.Width)  / 2f,
                y + (BtnSize - sz.Height) / 2f);
        }
    }

    // ── Cleanup ───────────────────────────────────────────────────────────────

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _fntLg.Dispose();
            _fntMd.Dispose();
            _fntSm.Dispose();
        }
        base.Dispose(disposing);
    }
}
