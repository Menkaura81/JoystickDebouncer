namespace ShifterDebouncer;

partial class Form1
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        // ── Instantiate ───────────────────────────────────────────────────────
        panelTop        = new Panel();
        lblDevice       = new Label();
        cbDevices       = new ComboBox();
        btnStart        = new Button();
        txtDebounce     = new TextBox();
        lblDebounce     = new Label();
        splitMain       = new SplitContainer();
        lblButtons      = new Label();
        panelBtnScroll  = new Panel();
        buttonsPanel    = new ButtonsPanel();
        lblAxes         = new Label();
        panelAxesScroll = new Panel();
        axesPanel       = new AxesPanel();

        SuspendLayout();

        // ── Form ──────────────────────────────────────────────────────────────
        Text        = "ShifterDebouncer – Tester de Controladores";
        ClientSize  = new Size(1060, 680);
        MinimumSize = new Size(720, 500);
        BackColor   = Color.FromArgb(28, 28, 30);
        ForeColor   = Color.FromArgb(220, 220, 220);
        Font        = new Font("Segoe UI", 9f);
        Load       += Form1_Load;

        // ── Top bar ───────────────────────────────────────────────────────────
        panelTop.Dock      = DockStyle.Top;
        panelTop.Height    = 54;
        panelTop.BackColor = Color.FromArgb(37, 37, 38);

        lblDevice.Text      = "Dispositivo:";
        lblDevice.AutoSize  = true;
        lblDevice.ForeColor = Color.FromArgb(190, 190, 195);
        lblDevice.Font      = new Font("Segoe UI", 9.5f);
        lblDevice.Location  = new Point(14, 17);

        cbDevices.DropDownStyle = ComboBoxStyle.DropDownList;
        cbDevices.Size          = new Size(460, 26);
        cbDevices.Location      = new Point(118, 14);
        cbDevices.BackColor     = Color.FromArgb(55, 55, 58);
        cbDevices.ForeColor     = Color.White;
        cbDevices.Font          = new Font("Segoe UI", 9.5f);
        cbDevices.SelectedIndexChanged += cbDevices_SelectedIndexChanged;

        btnStart.Text      = "Start";
        btnStart.Size      = new Size(100, 30);
        btnStart.Location  = new Point(590, 12);
        btnStart.FlatStyle = FlatStyle.Flat;
        btnStart.BackColor = Color.FromArgb(0, 122, 204);
        btnStart.ForeColor = Color.White;
        btnStart.Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btnStart.Cursor    = Cursors.Hand;
        btnStart.FlatAppearance.BorderColor = Color.FromArgb(0, 95, 180);
        btnStart.Click += BtnStart_Click;

        txtDebounce.Text      = "100";
        txtDebounce.Size      = new Size(65, 26);
        txtDebounce.Location  = new Point(704, 15);
        txtDebounce.BackColor = Color.FromArgb(55, 55, 58);
        txtDebounce.ForeColor = Color.White;
        txtDebounce.Font      = new Font("Segoe UI", 9.5f);
        txtDebounce.TextAlign = HorizontalAlignment.Center;
        txtDebounce.MaxLength = 6;

        lblDebounce.Text      = "Debounce time (ms)";
        lblDebounce.AutoSize  = true;
        lblDebounce.ForeColor = Color.FromArgb(190, 190, 195);
        lblDebounce.Font      = new Font("Segoe UI", 9.5f);
        lblDebounce.Location  = new Point(778, 17);

        panelTop.Controls.AddRange([lblDevice, cbDevices, btnStart, txtDebounce, lblDebounce]);

        // ── Split container ───────────────────────────────────────────────────
        splitMain.Dock             = DockStyle.Fill;
        splitMain.Orientation      = Orientation.Vertical;
        splitMain.SplitterDistance = 640;
        splitMain.SplitterWidth    = 5;
        splitMain.BackColor        = Color.FromArgb(55, 55, 58);   // splitter colour
        splitMain.Panel1.BackColor = Color.FromArgb(28, 28, 30);
        splitMain.Panel2.BackColor = Color.FromArgb(28, 28, 30);

        // ── Buttons section (left panel) ──────────────────────────────────────
        lblButtons.Text      = "  BOTONES";
        lblButtons.Dock      = DockStyle.Top;
        lblButtons.Height    = 26;
        lblButtons.Font      = new Font("Segoe UI", 8f, FontStyle.Bold);
        lblButtons.ForeColor = Color.FromArgb(130, 130, 138);
        lblButtons.BackColor = Color.FromArgb(37, 37, 38);
        lblButtons.TextAlign = ContentAlignment.MiddleLeft;

        panelBtnScroll.Dock       = DockStyle.Fill;
        panelBtnScroll.AutoScroll = true;
        panelBtnScroll.BackColor  = Color.FromArgb(28, 28, 30);

        // buttonsPanel starts at origin; width tracks container via SizeChanged
        buttonsPanel.Location = Point.Empty;
        buttonsPanel.Width    = 620;
        buttonsPanel.Height   = 0;

        panelBtnScroll.Controls.Add(buttonsPanel);
        splitMain.Panel1.Controls.Add(panelBtnScroll);
        splitMain.Panel1.Controls.Add(lblButtons);   // DockStyle.Top → above scroll panel

        // ── Axes section (right panel) ────────────────────────────────────────
        lblAxes.Text      = "  EJES";
        lblAxes.Dock      = DockStyle.Top;
        lblAxes.Height    = 26;
        lblAxes.Font      = new Font("Segoe UI", 8f, FontStyle.Bold);
        lblAxes.ForeColor = Color.FromArgb(130, 130, 138);
        lblAxes.BackColor = Color.FromArgb(37, 37, 38);
        lblAxes.TextAlign = ContentAlignment.MiddleLeft;

        panelAxesScroll.Dock       = DockStyle.Fill;
        panelAxesScroll.AutoScroll = true;
        panelAxesScroll.BackColor  = Color.FromArgb(28, 28, 30);

        axesPanel.Location = Point.Empty;
        axesPanel.Width    = 400;
        axesPanel.Height   = 0;

        panelAxesScroll.Controls.Add(axesPanel);
        splitMain.Panel2.Controls.Add(panelAxesScroll);
        splitMain.Panel2.Controls.Add(lblAxes);

        // ── Compose ───────────────────────────────────────────────────────────
        Controls.Add(splitMain);    // Fill – must be added before DockStyle.Top panels
        Controls.Add(panelTop);

        ResumeLayout(false);
    }

    // ── Field declarations ────────────────────────────────────────────────────
    private Panel          panelTop        = null!;
    private Label          lblDevice       = null!;
    private ComboBox       cbDevices       = null!;
    private Button         btnStart        = null!;
    private TextBox        txtDebounce     = null!;
    private Label          lblDebounce     = null!;
    private SplitContainer splitMain       = null!;
    private Label          lblButtons      = null!;
    private Panel          panelBtnScroll  = null!;
    private ButtonsPanel   buttonsPanel    = null!;
    private Label          lblAxes         = null!;
    private Panel          panelAxesScroll = null!;
    private AxesPanel      axesPanel       = null!;
}
