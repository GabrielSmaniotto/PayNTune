// Pay 'n' Tune - interface com tema inspirado em GTA VI (por do sol neon de Vice City)
// Janelas sem borda do Windows: barra de titulo, botoes, lista, chaves, dialogos e barra de rolagem desenhados aqui.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace OtimizadorJogos
{
    // ================================================================== tema
    static class Theme
    {
        public const string Name = "Pay 'n' Tune";
        public static readonly Color Pink = Color.FromArgb(255, 46, 136);
        public static readonly Color Orange = Color.FromArgb(255, 145, 64);
        public static readonly Color Purple = Color.FromArgb(110, 44, 235);
        public static readonly Color Gold = Color.FromArgb(255, 205, 86);
        public static readonly Color Blood = Color.FromArgb(235, 52, 72);
        public static readonly Color Night = Color.FromArgb(16, 9, 28);     // fundo
        public static readonly Color Night2 = Color.FromArgb(28, 16, 47);   // cartoes
        public static readonly Color Night3 = Color.FromArgb(46, 27, 76);   // hover / trilhos
        public static readonly Color Line = Color.FromArgb(70, 44, 110);    // bordas
        public static readonly Color Text = Color.FromArgb(246, 240, 255);
        public static readonly Color Muted = Color.FromArgb(178, 160, 208);

        public static string LogFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PayNTune", "logs"); }
        }

        public static string Stars(int v, int max)
        {
            int n = max <= 0 ? 0 : (int)Math.Round(5.0 * Math.Min(v, max) / max);
            return new string('★', n) + new string('☆', 5 - n);
        }

        public static void Sunset(Graphics g, RectangleF r, float angle, int alpha = 255)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var br = new LinearGradientBrush(r, Orange, Purple, angle))
            {
                br.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Color.FromArgb(alpha, Orange), Color.FromArgb(alpha, Pink), Color.FromArgb(alpha, Purple) },
                    Positions = new[] { 0f, 0.5f, 1f }
                };
                g.FillRectangle(br, r);
            }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Font Black(float size, bool italic = true)
        {
            try { return new Font("Segoe UI Black", size, italic ? FontStyle.Italic : FontStyle.Regular); }
            catch { return new Font("Segoe UI", size, FontStyle.Bold | (italic ? FontStyle.Italic : FontStyle.Regular)); }
        }

        // Chave liga/desliga neon
        public static void DrawToggle(Graphics g, Rectangle r, bool on, bool hover, bool enabled)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int a = enabled ? 255 : 110;
            using (var track = Round(r, r.Height / 2f))
            {
                if (on)
                {
                    using (var br = new LinearGradientBrush(r, Orange, Pink, 0f))
                    {
                        br.InterpolationColors = new ColorBlend { Colors = new[] { Color.FromArgb(a, Orange), Color.FromArgb(a, Pink) }, Positions = new[] { 0f, 1f } };
                        g.FillPath(br, track);
                    }
                    if (hover && enabled) using (var glow = new Pen(Color.FromArgb(120, Pink), 3f)) g.DrawPath(glow, track);
                }
                else
                {
                    using (var br = new SolidBrush(Color.FromArgb(a, hover && enabled ? Night3 : Color.FromArgb(36, 21, 60)))) g.FillPath(br, track);
                    using (var pen = new Pen(Color.FromArgb(a, Line), 1.5f)) g.DrawPath(pen, track);
                }
            }
            int pad = Math.Max(2, r.Height / 7);
            int k = r.Height - pad * 2;
            int kx = on ? r.Right - pad - k : r.X + pad;
            var knob = new Rectangle(kx, r.Y + pad, k, k);
            using (var sh = new SolidBrush(Color.FromArgb(enabled ? 70 : 30, 0, 0, 0))) g.FillEllipse(sh, knob.X, knob.Y + 1, k, k);
            using (var kb = new SolidBrush(Color.FromArgb(a, on ? Color.White : Color.FromArgb(190, 176, 215)))) g.FillEllipse(kb, knob);
        }
    }

    [System.ComponentModel.DesignerCategory("")]
    class Smooth : Control
    {
        public Smooth()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }

    // ================================================================== botao neon
    class NeonButton : Smooth
    {
        public bool Primary;
        bool hover, down;
        readonly float S;

        public NeonButton(string text, bool primary, float s)
        {
            S = s; Primary = primary; Text = text; Cursor = Cursors.Hand;
            Font = primary ? new Font("Segoe UI Semibold", 10.5f) : new Font("Segoe UI Semibold", 9.5f);
            Margin = new Padding((int)(8 * s), 0, 0, 0);
            Fit();
        }

        public void Fit()
        {
            var sz = TextRenderer.MeasureText(Text, Font);
            Size = new Size(Math.Max((int)((Primary ? 170 : 120) * S), sz.Width + (int)(36 * S)), (int)(40 * S));
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Fit(); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Night);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            if (down) r.Inflate(-1, -1);
            using (var path = Theme.Round(r, 8 * S))
            {
                if (Primary)
                {
                    int a = Enabled ? 255 : 70;
                    using (var br = new LinearGradientBrush(r, Theme.Orange, Theme.Purple, 0f))
                    {
                        br.InterpolationColors = new ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(a, Theme.Orange), Color.FromArgb(a, Theme.Pink), Color.FromArgb(a, Theme.Purple) },
                            Positions = new[] { 0f, 0.55f, 1f }
                        };
                        g.FillPath(br, path);
                    }
                    if (hover && Enabled) using (var hl = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillPath(hl, path);
                }
                else
                {
                    using (var br = new SolidBrush(hover && Enabled ? Theme.Night3 : Theme.Night2)) g.FillPath(br, path);
                    using (var pen = new Pen(hover && Enabled ? Theme.Pink : Theme.Line, 1.2f)) g.DrawPath(pen, path);
                }
            }
            var fore = Enabled ? Color.White : Color.FromArgb(120, 105, 145);
            TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // ================================================================== chave com texto
    class ToggleSwitch : Smooth
    {
        bool on, hover;
        readonly float S;
        public event EventHandler CheckedChanged;
        public bool Checked { get { return on; } set { if (on != value) { on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } } }

        public ToggleSwitch(string text, float s)
        {
            S = s; Text = text; Cursor = Cursors.Hand; ForeColor = Theme.Text; Font = new Font("Segoe UI", 9.5f);
            var sz = TextRenderer.MeasureText(text, Font);
            Size = new Size((int)(52 * s) + sz.Width, (int)(40 * s));
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Night);
            int h = (int)(22 * S), w = (int)(40 * S);
            Theme.DrawToggle(g, new Rectangle(0, (Height - h) / 2, w, h), on, hover, Enabled);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(w + (int)(10 * S), 0, Width - w, Height),
                Enabled ? ForeColor : Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    // ================================================================== lista de missoes
    class OptionList : Smooth
    {
        class Row { public bool Header; public string Text; public Op Op; public bool On; public int Y, H; }
        readonly List<Row> rows = new List<Row>();
        readonly float S;
        int scroll, contentH, hover = -1;
        bool dragThumb; int dragY0, dragScroll0;
        public event EventHandler CheckedChanged;

        int P(int v) { return (int)Math.Round(v * S); }

        public OptionList(float s) { S = s; BackColor = Theme.Night; }

        public void SetOps(IEnumerable<Op> ops)
        {
            rows.Clear();
            string cat = null;
            foreach (var op in ops)
            {
                if (op.Category != cat) { cat = op.Category; rows.Add(new Row { Header = true, Text = cat }); }
                rows.Add(new Row { Op = op, On = op.On, Text = op.Title });
            }
            Relayout();
        }

        void Relayout()
        {
            int y = P(6);
            foreach (var r in rows) { r.Y = y; r.H = r.Header ? P(44) : P(68); y += r.H; }
            contentH = y + P(10);
            Clamp();
            Invalidate();
        }

        int MaxScroll { get { return Math.Max(0, contentH - Height); } }
        void Clamp() { scroll = Math.Max(0, Math.Min(scroll, MaxScroll)); }

        public List<Op> CheckedOps { get { return rows.Where(r => !r.Header && r.On).Select(r => r.Op).ToList(); } }
        public int CheckedCount { get { return rows.Count(r => !r.Header && r.On); } }
        public void SetAll(bool v) { foreach (var r in rows) if (!r.Header) r.On = v; Invalidate(); Raise(); }
        void Raise() { if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }

        Rectangle TrackRect { get { return new Rectangle(Width - P(10), P(6), P(6), Height - P(12)); } }
        Rectangle ThumbRect
        {
            get
            {
                var t = TrackRect;
                if (MaxScroll == 0) return Rectangle.Empty;
                int h = Math.Max(P(40), (int)(t.Height * (Height / (double)contentH)));
                int y = t.Y + (int)((t.Height - h) * (scroll / (double)MaxScroll));
                return new Rectangle(t.X, y, t.Width, h);
            }
        }

        int RowAt(int y)
        {
            int cy = y + scroll;
            for (int i = 0; i < rows.Count; i++) if (cy >= rows[i].Y && cy < rows[i].Y + rows[i].H) return i;
            return -1;
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Clamp(); }
        protected override void OnMouseWheel(MouseEventArgs e) { scroll -= e.Delta * P(68) / 120; Clamp(); Invalidate(); base.OnMouseWheel(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            var th = ThumbRect;
            if (th != Rectangle.Empty && e.X >= TrackRect.X - P(4))
            {
                if (th.Contains(e.X, Math.Max(th.Y, Math.Min(e.Y, th.Bottom - 1))) && e.Y >= th.Y && e.Y < th.Bottom) { dragThumb = true; dragY0 = e.Y; dragScroll0 = scroll; }
                else { scroll += (e.Y < th.Y ? -1 : 1) * Height; Clamp(); Invalidate(); }
                return;
            }
            int i = RowAt(e.Y);
            if (i >= 0 && !rows[i].Header) { rows[i].On = !rows[i].On; Invalidate(); Raise(); }
        }

        protected override void OnMouseUp(MouseEventArgs e) { dragThumb = false; base.OnMouseUp(e); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragThumb)
            {
                var t = TrackRect; var th = ThumbRect;
                double ratio = MaxScroll / (double)Math.Max(1, t.Height - th.Height);
                scroll = dragScroll0 + (int)((e.Y - dragY0) * ratio); Clamp(); Invalidate();
                return;
            }
            int i = RowAt(e.Y);
            if (i >= 0 && rows[i].Header) i = -1;
            if (e.X >= TrackRect.X - P(4)) i = -1;
            if (i != hover) { hover = i; Invalidate(); }
            Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Night);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int left = P(18), right = Width - P(24);
            bool en = Enabled;

            using (var fTitle = new Font("Segoe UI Semibold", 10.5f))
            using (var fDesc = new Font("Segoe UI", 9f))
            using (var fHead = Theme.Black(10.5f))
            using (var fBadge = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i];
                    int y = r.Y - scroll;
                    if (y + r.H < 0 || y > Height) continue;

                    if (r.Header)
                    {
                        string t = r.Text.ToUpperInvariant();
                        var tr = new Rectangle(left + P(2), y + P(14), right - left, P(22));
                        TextRenderer.DrawText(g, t, fHead, tr, en ? Theme.Pink : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                        int tw = TextRenderer.MeasureText(t, fHead).Width;
                        float lx = left + P(2) + tw + P(12);
                        if (lx < right) Theme.Sunset(g, new RectangleF(lx, y + P(25), right - lx, Math.Max(1, P(2))), 0f, en ? 150 : 60);
                        continue;
                    }

                    var card = new RectangleF(left, y + P(3), right - left, r.H - P(6));
                    using (var path = Theme.Round(card, 10 * S))
                    {
                        using (var cb = new SolidBrush(i == hover && en ? Theme.Night3 : Theme.Night2)) g.FillPath(cb, path);
                        if (r.On && en)
                        {
                            // faixa neon na borda esquerda dos itens ligados
                            g.SetClip(path);
                            Theme.Sunset(g, new RectangleF(card.X, card.Y, P(4), card.Height), 90f);
                            g.ResetClip();
                        }
                        using (var pen = new Pen(i == hover && en ? Color.FromArgb(150, Theme.Pink) : Theme.Line, 1f)) g.DrawPath(pen, path);
                    }

                    int th = P(22), tw2 = P(40);
                    Theme.DrawToggle(g, new Rectangle((int)card.X + P(18), (int)(card.Y + (card.Height - th) / 2), tw2, th), r.On, i == hover, en);

                    int tx = (int)card.X + P(18) + tw2 + P(16);
                    int badgeW = r.Op.Reboot ? P(86) : 0;
                    int textW = (int)card.Right - tx - badgeW - P(14);
                    Color titleC = !en ? Theme.Muted : (r.Op.Risky ? Color.FromArgb(255, 110, 125) : Theme.Text);
                    TextRenderer.DrawText(g, r.Text, fTitle, new Rectangle(tx, (int)card.Y + P(8), textW, P(22)), titleC,
                        TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                    TextRenderer.DrawText(g, r.Op.Desc, fDesc, new Rectangle(tx, (int)card.Y + P(30), textW, P(28)), Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

                    if (r.Op.Reboot)
                    {
                        var b = new RectangleF(card.Right - badgeW - P(4), card.Y + (card.Height - P(20)) / 2, badgeW - P(10), P(20));
                        using (var bp = Theme.Round(b, P(10)))
                        using (var pen = new Pen(Color.FromArgb(en ? 200 : 90, Theme.Orange), 1.2f))
                            g.DrawPath(pen, bp);
                        TextRenderer.DrawText(g, "REINICIAR", fBadge, Rectangle.Round(b), Color.FromArgb(en ? 255 : 120, Theme.Orange),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
            }

            // barra de rolagem fina com gradiente
            var thumb = ThumbRect;
            if (thumb != Rectangle.Empty)
            {
                using (var tp = Theme.Round(TrackRect, P(3)))
                using (var tb = new SolidBrush(Theme.Night2)) g.FillPath(tb, tp);
                using (var hp = Theme.Round(thumb, P(3)))
                {
                    g.SetClip(hp);
                    Theme.Sunset(g, thumb, 90f, en ? 255 : 90);
                    g.ResetClip();
                }
            }
        }
    }

    // ================================================================== janela base sem borda
    class ThemedForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        protected readonly float S;
        protected readonly Panel Body;
        readonly TitleBar bar;
        public bool Resizable = true;

        protected int P(int v) { return (int)Math.Round(v * S); }

        public ThemedForm(bool showMinMax = true)
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            BackColor = Theme.Night;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9.5f);
            using (var g = CreateGraphics()) S = g.DpiX / 96f;
            Padding = new Padding(P(4));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Night };
            bar = new TitleBar(this, showMinMax) { Dock = DockStyle.Top, Height = P(38) };
            Controls.Add(Body); Controls.Add(bar);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style |= 0x00020000 | 0x00080000; // WS_MINIMIZEBOX | WS_SYSMENU (minimizar pela barra de tarefas)
                cp.ClassStyle |= 0x00020000;          // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (bar != null) bar.Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (WindowState == FormWindowState.Maximized) return;
            using (var pen = new Pen(Color.FromArgb(120, Theme.Pink), 1f)) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Padding = WindowState == FormWindowState.Maximized ? Padding.Empty : new Padding(P(4));
            Invalidate();
        }

        public void ToggleMax()
        {
            if (!Resizable) return;
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else { MaximizedBounds = Screen.FromHandle(Handle).WorkingArea; WindowState = FormWindowState.Maximized; }
        }

        public void StartDrag()
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, (IntPtr)2 /*HTCAPTION*/, IntPtr.Zero);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x84 /*WM_NCHITTEST*/ && Resizable && WindowState == FormWindowState.Normal && (int)m.Result == 1)
            {
                var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF)));
                int gr = P(6);
                bool l = p.X < gr, r = p.X >= ClientSize.Width - gr, t = p.Y < gr, b = p.Y >= ClientSize.Height - gr;
                int hit = 0;
                if (t && l) hit = 13; else if (t && r) hit = 14; else if (b && l) hit = 16; else if (b && r) hit = 17;
                else if (l) hit = 10; else if (r) hit = 11; else if (t) hit = 12; else if (b) hit = 15;
                if (hit != 0) m.Result = (IntPtr)hit;
            }
        }

        // ---- barra de titulo
        class TitleBar : Smooth
        {
            readonly ThemedForm f;
            readonly ChromeBtn bMin, bMax, bClose;

            public TitleBar(ThemedForm form, bool minMax)
            {
                f = form; BackColor = Theme.Night;
                Padding = new Padding(0, 0, 0, Math.Max(1, (int)f.S)); // deixa a linha neon visivel sob os botoes
                // ordem de Dock: o ultimo adicionado fica mais a direita -> [ - ] [ □ ] [ X ]
                if (minMax)
                {
                    bMin = new ChromeBtn(ChromeBtn.Kind.Min, f.S) { Dock = DockStyle.Right };
                    bMin.Click += (s, e) => f.WindowState = FormWindowState.Minimized;
                    bMax = new ChromeBtn(ChromeBtn.Kind.Max, f.S) { Dock = DockStyle.Right };
                    bMax.Click += (s, e) => f.ToggleMax();
                    Controls.Add(bMin); Controls.Add(bMax);
                    f.Resize += (s, e) => bMax.Invalidate();
                }
                bClose = new ChromeBtn(ChromeBtn.Kind.Close, f.S) { Dock = DockStyle.Right };
                bClose.Click += (s, e) => f.Close();
                Controls.Add(bClose);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                if (e.Clicks == 2) f.ToggleMax(); else f.StartDrag();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Theme.Night);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int s = (int)(18 * f.S);
                int x = (int)(12 * f.S);
                try { if (f.Icon != null) using (var ic = new Icon(f.Icon, s, s)) g.DrawIcon(ic, new Rectangle(x, (Height - s) / 2, s, s)); } catch { }
                using (var ft = Theme.Black(10f))
                    TextRenderer.DrawText(g, f.Text, ft, new Rectangle(x + s + (int)(10 * f.S), 0, Width - 200, Height), Theme.Text,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                // linha neon na base da barra
                Theme.Sunset(g, new RectangleF(0, Height - Math.Max(1, (int)f.S), Width, Math.Max(1, (int)f.S)), 0f, 160);
            }
        }

        class ChromeBtn : Smooth
        {
            public enum Kind { Min, Max, Close }
            readonly Kind kind; readonly float S; bool hover, down;

            public ChromeBtn(Kind k, float s)
            {
                kind = k; S = s; Width = (int)(46 * s); BackColor = Theme.Night;
            }
            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                var form = FindForm();
                bool max = form != null && form.WindowState == FormWindowState.Maximized;
                g.Clear(Theme.Night);
                if (hover)
                {
                    if (kind == Kind.Close)
                    {
                        using (var br = new LinearGradientBrush(ClientRectangle, Theme.Pink, Theme.Blood, 90f)) g.FillRectangle(br, ClientRectangle);
                    }
                    else using (var br = new SolidBrush(down ? Theme.Night2 : Theme.Night3)) g.FillRectangle(br, ClientRectangle);
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float cx = Width / 2f, cy = (Height - Math.Max(1, (int)S)) / 2f, h = 5f * S;
                Color c = hover ? Color.White : (kind == Kind.Close ? Theme.Pink : Theme.Muted);
                using (var pen = new Pen(c, 1.4f * S))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    if (kind == Kind.Min) g.DrawLine(pen, cx - h, cy + 0.5f, cx + h, cy + 0.5f);
                    else if (kind == Kind.Close) { g.DrawLine(pen, cx - h, cy - h, cx + h, cy + h); g.DrawLine(pen, cx + h, cy - h, cx - h, cy + h); }
                    else if (!max) using (var p = Theme.Round(new RectangleF(cx - h, cy - h, h * 2, h * 2), 2f * S)) g.DrawPath(pen, p);
                    else
                    {
                        float o = 2.2f * S;
                        using (var p1 = Theme.Round(new RectangleF(cx - h + o, cy - h - o + o, h * 2 - o, h * 2 - o), 2f * S)) { }
                        g.DrawLines(pen, new[] { new PointF(cx - h + o, cy - h), new PointF(cx + h, cy - h), new PointF(cx + h, cy + h - o) });
                        using (var p2 = Theme.Round(new RectangleF(cx - h, cy - h + o, h * 2 - o, h * 2 - o), 2f * S)) g.DrawPath(pen, p2);
                    }
                }
            }
        }
    }

    // ================================================================== dialogo no tema
    class ThemedDialog : ThemedForm
    {
        ThemedDialog(string title, string text, string yes, string no, bool danger) : base(false)
        {
            Resizable = false;
            Text = title;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            var font = new Font("Segoe UI", 10f);
            int w = P(520);
            var sz = TextRenderer.MeasureText(text, font, new Size(w - P(56), 2000), TextFormatFlags.WordBreak);
            ClientSize = new Size(w, sz.Height + P(38) + P(48) + P(72) + P(8));

            var accent = new Panel { Dock = DockStyle.Top, Height = P(4) };
            accent.Paint += (s, e) =>
            {
                if (danger) using (var b = new SolidBrush(Theme.Blood)) e.Graphics.FillRectangle(b, accent.ClientRectangle);
                else Theme.Sunset(e.Graphics, accent.ClientRectangle, 0f);
            };
            var lbl = new Label
            {
                Dock = DockStyle.Fill, Text = text, Font = font, ForeColor = Theme.Text, BackColor = Theme.Night,
                Padding = new Padding(P(24), P(20), P(24), 0)
            };
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = P(72), FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(P(16), P(16), P(16), P(16)), BackColor = Theme.Night, WrapContents = false };
            var bYes = new NeonButton(yes, true, S) { MinimumSize = Size.Empty };
            bYes.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            bottom.Controls.Add(bYes);
            if (no != null)
            {
                var bNo = new NeonButton(no, false, S);
                bNo.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
                bottom.Controls.Add(bNo);
                CancelButtonFallback = bNo;
            }
            Body.Controls.Add(lbl); Body.Controls.Add(bottom); Body.Controls.Add(accent);
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
                if (e.KeyCode == Keys.Enter) { DialogResult = DialogResult.OK; Close(); }
            };
        }
        Control CancelButtonFallback;

        public static bool Ask(IWin32Window owner, string title, string text, string yes, string no, bool danger = false)
        {
            using (var d = new ThemedDialog(title, text, yes, no, danger))
            {
                if (owner == null) d.StartPosition = FormStartPosition.CenterScreen;
                return d.ShowDialog(owner) == DialogResult.OK;
            }
        }
    }

    // ================================================================== cabecalho com por do sol
    class HeaderPanel : Smooth
    {
        public string Title = Theme.Name, Sub = "", Info = "";
        readonly float S;
        public HeaderPanel(float s) { S = s; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var r = ClientRectangle;
            Theme.Sunset(g, r, 0f);

            // sol retro com faixas
            int d = (int)(r.Height * 1.6);
            var sun = new Rectangle(r.Right - (int)(d * 0.9), r.Height / 6, d, d);
            using (var sb = new LinearGradientBrush(sun, Color.FromArgb(190, Theme.Gold), Color.FromArgb(0, Theme.Pink), 90f))
                g.FillEllipse(sb, sun);
            using (var stripe = new SolidBrush(Color.FromArgb(90, Theme.Purple)))
                for (float y = r.Height * 0.5f, h = 2 * S; y < r.Height; y += 9 * S, h += 0.8f * S)
                    g.FillRectangle(stripe, sun.Left, y, sun.Width, h);
            // palmeiras estilizadas (silhueta)
            using (var palm = new SolidBrush(Color.FromArgb(150, 40, 10, 60)))
            {
                DrawPalm(g, palm, r.Right - (int)(d * 0.95), r.Bottom, r.Height * 0.95f);
                DrawPalm(g, palm, r.Right - (int)(d * 0.25), r.Bottom, r.Height * 0.75f);
            }
            using (var fade = new LinearGradientBrush(r, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(150, Theme.Night), 90f))
                g.FillRectangle(fade, r);

            float x = 22 * S;
            using (var tf = Theme.Black(28f))
            {
                using (var sh = new SolidBrush(Color.FromArgb(120, 40, 0, 60))) g.DrawString(Title, tf, sh, x + 3 * S, 4 * S + 3 * S);
                g.DrawString(Title, tf, Brushes.White, x, 4 * S);
            }
            using (var sf = Theme.Black(10f, false))
            using (var sb2 = new SolidBrush(Color.FromArgb(255, 238, 250)))
                g.DrawString(Sub, sf, sb2, x + 4 * S, 60 * S);
            using (var inf = new Font("Segoe UI", 9f))
            using (var ib = new SolidBrush(Color.FromArgb(230, 215, 245)))
                g.DrawString(Info, inf, ib, x + 4 * S, 82 * S);

            using (var stf = new Font("Segoe UI Symbol", 17f, FontStyle.Bold))
            {
                string stars = "★★★★★";
                var sz = g.MeasureString(stars, stf);
                float sx = r.Width - sz.Width - 20 * S, sy = 14 * S;
                using (var shb = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.DrawString(stars, stf, shb, sx + 2 * S, sy + 2 * S);
                g.DrawString(stars, stf, Brushes.White, sx, sy);
                using (var lf = Theme.Black(8f, false))
                {
                    string lbl = "NÍVEL DE DESEMPENHO";
                    var lsz = g.MeasureString(lbl, lf);
                    g.DrawString(lbl, lf, Brushes.White, r.Width - lsz.Width - 22 * S, sy + sz.Height);
                }
            }
        }

        void DrawPalm(Graphics g, Brush b, float x, float bottom, float h)
        {
            float top = bottom - h;
            using (var trunk = new GraphicsPath())
            {
                trunk.AddBezier(x - 3 * S, bottom, x - 2 * S, bottom - h * 0.5f, x + 8 * S, top + h * 0.25f, x + 10 * S, top + 6 * S);
                trunk.AddBezier(x + 14 * S, top + 6 * S, x + 12 * S, top + h * 0.25f, x + 2 * S, bottom - h * 0.5f, x + 3 * S, bottom);
                trunk.CloseFigure();
                g.FillPath(b, trunk);
            }
            var c = new PointF(x + 12 * S, top + 6 * S);
            float[] ang = { 200, 235, 270, 305, 340, 160 };
            foreach (var a in ang)
            {
                double rad = a * Math.PI / 180;
                float len = h * 0.38f;
                var tip = new PointF(c.X + (float)Math.Cos(rad) * len, c.Y + (float)Math.Sin(rad) * len * 0.55f + len * 0.25f);
                var mid = new PointF((c.X + tip.X) / 2, Math.Min(c.Y, tip.Y) - len * 0.18f);
                using (var leaf = new GraphicsPath())
                {
                    leaf.AddBezier(c, mid, mid, tip);
                    leaf.AddBezier(tip, new PointF(mid.X, mid.Y + 6 * S), new PointF(mid.X, mid.Y + 6 * S), new PointF(c.X, c.Y + 3 * S));
                    leaf.CloseFigure();
                    g.FillPath(b, leaf);
                }
            }
        }
    }

    // ================================================================== barra de progresso neon
    class NeonBar : Smooth
    {
        int val, max = 1;
        public void Set(int v, int m) { max = Math.Max(1, m); val = Math.Max(0, Math.Min(v, max)); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Night);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var p = Theme.Round(r, Height / 2f)) using (var b = new SolidBrush(Theme.Night3)) g.FillPath(b, p);
            float w = (float)(r.Width * (val / (double)max));
            if (w >= Height)
                using (var p = Theme.Round(new RectangleF(0, 0, w, r.Height), Height / 2f))
                { g.SetClip(p); Theme.Sunset(g, r, 0f); g.ResetClip(); }
        }
    }

    // ================================================================== janela de log
    class LogForm : ThemedForm
    {
        readonly RichTextBox rtb;
        readonly NeonBar pb;
        readonly Label status, stars, detail;
        readonly NeonButton bClose, bReboot, bFolder;
        bool running = true;
        public string LogFolder;

        public LogForm(string title)
        {
            Text = title + " - " + Theme.Name;
            ClientSize = new Size(P(940), P(640));
            MinimumSize = new Size(P(640), P(440));
            StartPosition = FormStartPosition.CenterParent;

            var top = new Panel { Dock = DockStyle.Top, Height = P(104), Padding = new Padding(P(22), P(14), P(22), P(12)), BackColor = Theme.Night };
            var row = new Panel { Dock = DockStyle.Top, Height = P(44), BackColor = Theme.Night };
            status = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = Theme.Black(16f), Text = title.ToUpperInvariant() + "...", TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            stars = new Label { Dock = DockStyle.Right, Width = P(160), ForeColor = Theme.Gold, Font = new Font("Segoe UI Symbol", 17f, FontStyle.Bold), Text = Theme.Stars(0, 1), TextAlign = ContentAlignment.MiddleRight };
            row.Controls.Add(status); row.Controls.Add(stars);
            detail = new Label { Dock = DockStyle.Top, Height = P(26), ForeColor = Theme.Muted, Text = "", AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            pb = new NeonBar { Dock = DockStyle.Top, Height = P(10) };
            top.Controls.Add(pb); top.Controls.Add(detail); top.Controls.Add(row);

            rtb = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true, BorderStyle = BorderStyle.None, DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.None, // rola com a roda do mouse, sem barra branca
                BackColor = Theme.Night2, ForeColor = Theme.Text, Font = new Font("Consolas", 10f)
            };
            var pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(P(22), 0, P(22), 0), BackColor = Theme.Night };
            var inner = new RoundedHost(S) { Dock = DockStyle.Fill, Padding = new Padding(P(14)) };
            inner.Controls.Add(rtb); pad.Controls.Add(inner);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = P(72), FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(P(14), P(16), P(14), P(12)), WrapContents = false, BackColor = Theme.Night };
            bClose = new NeonButton("Fechar", true, S) { Enabled = false };
            bClose.Click += (s, e) => Close();
            bReboot = new NeonButton("Reiniciar agora", false, S) { Visible = false };
            bReboot.Click += (s, e) =>
            {
                if (ThemedDialog.Ask(this, "Reiniciar", "Salve seus trabalhos abertos.\n\nReiniciar o computador agora?", "Reiniciar", "Agora não"))
                    Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5") { CreateNoWindow = true, UseShellExecute = false });
            };
            bFolder = new NeonButton("Abrir pasta de logs", false, S);
            bFolder.Click += (s, e) => { if (LogFolder != null && Directory.Exists(LogFolder)) Process.Start("explorer.exe", "\"" + LogFolder + "\""); };
            bottom.Controls.Add(bClose); bottom.Controls.Add(bReboot); bottom.Controls.Add(bFolder);

            Body.Controls.Add(pad); Body.Controls.Add(bottom); Body.Controls.Add(top);
            FormClosing += (s, e) => { if (running && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        }

        public void Append(string s, Color c)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string, Color>(Append), s, c); } catch { } return; }
            rtb.SelectionStart = rtb.TextLength;
            rtb.SelectionLength = 0;
            rtb.SelectionColor = c;
            rtb.AppendText(s + "\n");
            rtb.ScrollToCaret();
        }

        public void SetProgress(int v, int max, string text)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<int, int, string>(SetProgress), v, max, text); } catch { } return; }
            pb.Set(v, max);
            stars.Text = Theme.Stars(v, max);
            detail.Text = text;
        }

        public void Finish(string banner, string text, bool ok, bool reboot)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string, string, bool, bool>(Finish), banner, text, ok, reboot); } catch { } return; }
            running = false;
            pb.Set(1, 1);
            stars.Text = ok ? "★★★★★" : "☆☆☆☆☆";
            status.Text = banner;
            status.Font = Theme.Black(21f);
            status.ForeColor = ok ? Theme.Gold : Theme.Blood;
            detail.Text = text;
            bClose.Enabled = true;
            bReboot.Visible = reboot;
            bClose.Focus();
        }

        // painel com cantos arredondados para o log
        class RoundedHost : Panel
        {
            readonly float S;
            public RoundedHost(float s) { S = s; BackColor = Theme.Night2; DoubleBuffered = true; ResizeRedraw = true; }
            protected override void OnPaintBackground(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Theme.Night);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), 12 * S))
                {
                    using (var b = new SolidBrush(Theme.Night2)) g.FillPath(b, p);
                    using (var pen = new Pen(Theme.Line, 1f)) g.DrawPath(pen, p);
                }
            }
        }
    }

    // ================================================================== janela principal
    class MainForm : ThemedForm
    {
        readonly OptionList list;
        readonly ToggleSwitch chkRp;
        readonly NeonButton bOpt, bRes, bAll, bNone;
        readonly List<Op> ops = Ops.Build();

        public MainForm()
        {
            Text = Theme.Name;
            ClientSize = new Size(P(1080), P(760));
            MinimumSize = new Size(P(860), P(560));
            StartPosition = FormStartPosition.CenterScreen;

            var header = new HeaderPanel(S) { Dock = DockStyle.Top, Height = P(112), Sub = "OTIMIZADOR DE JOGOS", Info = Sys.SysInfo() };

            list = new OptionList(S) { Dock = DockStyle.Fill };
            list.SetOps(ops);
            list.CheckedChanged += (s, e) => UpdateCount();

            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = P(76), ColumnCount = 2, RowCount = 1, Padding = new Padding(P(18), P(16), P(18), P(12)), BackColor = Theme.Night };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var left = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty, BackColor = Theme.Night };
            chkRp = new ToggleSwitch("Salvar o jogo antes (ponto de restauração)", S) { Checked = true, Margin = new Padding(0, 0, P(18), 0) };
            bAll = new NeonButton("Marcar todos", false, S); bAll.Click += (s, e) => list.SetAll(true);
            bNone = new NeonButton("Desmarcar todos", false, S); bNone.Click += (s, e) => list.SetAll(false);
            left.Controls.Add(chkRp); left.Controls.Add(bAll); left.Controls.Add(bNone);
            var right = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Theme.Night };
            bRes = new NeonButton("Restaurar padrão", false, S); bRes.Click += (s, e) => Execute(true);
            bOpt = new NeonButton("Iniciar missão", true, S); bOpt.Click += (s, e) => Execute(false);
            right.Controls.Add(bRes); right.Controls.Add(bOpt);
            bottom.Controls.Add(left, 0, 0); bottom.Controls.Add(right, 1, 0);

            var neon = new Panel { Dock = DockStyle.Bottom, Height = Math.Max(2, P(2)) };
            neon.Paint += (s, e) => Theme.Sunset(e.Graphics, neon.ClientRectangle, 0f);

            Body.Controls.Add(list); Body.Controls.Add(neon); Body.Controls.Add(bottom); Body.Controls.Add(header);
            Shown += (s, e) => { UpdateCount(); list.Focus(); };
        }

        void UpdateCount()
        {
            int n = list.CheckedCount;
            bOpt.Text = "▶  Iniciar missão (" + n + ")";
            bRes.Text = "Restaurar padrão (" + n + ")";
            bOpt.Enabled = bRes.Enabled = n > 0;
        }

        void SetBusy(bool busy)
        {
            list.Enabled = chkRp.Enabled = bAll.Enabled = bNone.Enabled = !busy;
            if (busy) bOpt.Enabled = bRes.Enabled = false; else UpdateCount();
        }

        void Execute(bool restore)
        {
            var sel = list.CheckedOps;
            if (sel.Count == 0) return;
            string q = restore
                ? "Voltar ao padrão do Windows os " + sel.Count + " item(ns) selecionado(s)?\n\nItens de limpeza não têm restauração e serão ignorados."
                : "Começar a missão com " + sel.Count + " otimização(ões) selecionada(s)?";
            if (!ThemedDialog.Ask(this, restore ? "Restaurar padrão" : "Iniciar missão", q, restore ? "Restaurar" : "Bora!", "Cancelar")) return;
            if (!restore && sel.Any(o => o.Risky) &&
                !ThemedDialog.Ask(this, "Atenção: redução de segurança",
                    "Você marcou \"Desligar VBS, Integridade de Memória e Credential Guard\".\n\n" +
                    "Isso deixa o PC mais vulnerável: drivers maliciosos ficam mais fáceis de carregar e senhas salvas na memória ficam menos protegidas.\n\n" +
                    "Jogos com anti-cheat no kernel podem travar ao abrir com a VBS desligada.\n\nContinuar mesmo assim?",
                    "Continuar", "Cancelar", true))
                return;

            bool rp = chkRp.Checked;
            string folder = Theme.LogFolder;
            var lf = new LogForm(restore ? "Restaurando padrões" : "Missão em andamento") { LogFolder = folder };
            SetBusy(true);
            lf.FormClosed += (s, e) => SetBusy(false);
            lf.Show(this);
            var log = new Log(lf.Append, Path.Combine(folder, (restore ? "restaurar-" : "otimizar-") + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"));
            var t = new Thread(() => Worker(sel, restore, rp, log, lf)) { IsBackground = true };
            t.Start();
        }

        internal static void Worker(List<Op> sel, bool restore, bool rp, Log log, LogForm lf)
        {
            var sw = Stopwatch.StartNew();
            int total = sel.Count + (rp ? 1 : 0), step = 0;
            bool reboot = false;
            log.Head("NOVA MISSÃO: " + (restore ? "RESTAURAR PADRÃO" : "OTIMIZAR") + " - " + sel.Count + " item(ns) - " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
            log.Dim("Log salvo em: " + log.FilePath);
            int procBefore = Process.GetProcesses().Length;
            log.Info("Processos rodando agora: " + procBefore);
            log.Info("");

            if (rp)
            {
                lf.SetProgress(step, total, "Salvando o jogo (ponto de restauração)...");
                log.Head("[Salvando o jogo] Ponto de restauração");
                string desc = Theme.Name + (restore ? " - antes de restaurar" : " - antes de otimizar");
                if (!Sys.RestorePoint(log, desc))
                {
                    log.Err("WASTED - operação cancelada para sua segurança: nada foi alterado.");
                    log.Info("Dica: desligue \"Salvar o jogo antes\" para continuar mesmo assim.");
                    lf.Finish("WASTED", "Não foi possível criar o ponto de restauração. Nada foi alterado.", false, false);
                    log.Close();
                    return;
                }
                step++;
                log.Info("");
            }

            int i = 0;
            foreach (var op in sel)
            {
                i++;
                lf.SetProgress(step, total, "Missão " + i + "/" + sel.Count + ": " + op.Title);
                log.Head("[Missão " + i + "/" + sel.Count + "] " + op.Title);
                var action = restore ? op.Restore : op.Apply;
                if (action == null) log.Dim("Ação única, não há o que restaurar - ignorado");
                else
                {
                    try { action(log); if (op.Reboot) reboot = true; }
                    catch (Exception ex) { log.Err("Erro inesperado: " + ex.Message); }
                }
                step++;
                log.Info("");
            }

            int procAfter = Process.GetProcesses().Length;
            log.Info("Processos: " + procBefore + " → " + procAfter + " agora" + (reboot ? " (o número final aparece depois de reiniciar)" : ""));
            log.Info("Tempo: " + sw.Elapsed.TotalSeconds.ToString("0.0") + " s  •  " + log.Errors + " erro(s), " + log.Warnings + " aviso(s)");
            if (reboot) log.Warn("Reinicie o computador para aplicar todas as alterações.");
            bool ok = log.Errors == 0;
            if (ok) log.Head("MISSION PASSED!  Respect +");
            else log.Err("WASTED - " + log.Errors + " erro(s). Veja as linhas em vermelho acima.");
            string detail = ok
                ? "Respect +   •   " + sel.Count + " item(ns) em " + sw.Elapsed.TotalSeconds.ToString("0.0") + " s" + (reboot ? "   •   reinicie o PC" : "")
                : log.Errors + " erro(s) - veja o log" + (reboot ? "   •   reinicie o PC" : "");
            lf.Finish(ok ? "MISSION PASSED!" : "WASTED", detail, ok, reboot);
            log.Close();
        }
    }

    // ================================================================== entrada
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 2 && args[0] == "--snap") { Snap(args[1]); return; }
            if (args.Length >= 1 && args[0] == "--limpar-ram") { QuickRam(); return; }
            Application.Run(new MainForm());
        }

        // Atalho: so limpa a RAM, mostrando a janela de log (sem perguntas, sem ponto de restauracao)
        static void QuickRam()
        {
            var op = Ops.Build().First(o => o.Title == Ops.RamTitle);
            string folder = Theme.LogFolder;
            var lf = new LogForm("Limpando a memória RAM") { LogFolder = folder, StartPosition = FormStartPosition.CenterScreen };
            lf.Shown += (o, e) =>
            {
                var log = new Log(lf.Append, Path.Combine(folder, "limpar-ram-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"));
                new Thread(() => MainForm.Worker(new List<Op> { op }, false, false, log, lf)) { IsBackground = true }.Start();
            };
            Application.Run(lf);
        }

        // Captura de tela para teste visual (nao altera nada no sistema)
        static void Snap(string dir)
        {
            var f = new MainForm { StartPosition = FormStartPosition.CenterScreen, TopMost = true };
            f.Show(); Application.DoEvents(); Thread.Sleep(800); Application.DoEvents();
            Capture(f, Path.Combine(dir, "main.png"));

            var dlg = new Thread(() => { });
            var lf = new LogForm("Missão em andamento") { TopMost = true, StartPosition = FormStartPosition.CenterScreen };
            lf.Show(); Application.DoEvents();
            var log = new Log(lf.Append, Path.Combine(dir, "snap-log.txt"));
            log.Head("NOVA MISSÃO: OTIMIZAR - 3 item(ns) - demonstração");
            log.Head("[Missão 1/3] Plano de energia Desempenho Máximo");
            log.Cmd("powercfg.exe /setactive e9a42b02-d5df-448d-aa00-03f14749eb61");
            log.Ok("Plano Desempenho Máximo ativo");
            log.Head("[Missão 2/3] Desativar serviços de diagnóstico");
            log.Cmd("sc.exe config \"DPS\" start= disabled");
            log.Ok("Serviço DPS → Desativado");
            log.Warn("DPS não parou agora - para de vez após reiniciar");
            log.Head("[Missão 3/3] Limpar memória RAM (cache em espera)");
            log.Ok("Cache em espera (standby list) limpo");
            log.Head("MISSION PASSED!  Respect +");
            lf.Finish("MISSION PASSED!", "Respect +   •   3 item(ns) em 4.2 s   •   reinicie o PC", true, true);
            Application.DoEvents(); Thread.Sleep(500); Application.DoEvents();
            Capture(lf, Path.Combine(dir, "passed.png"));
            log.Close();
            lf.Close();

            f.TopMost = false;
            var d = new ThemedDialogSnap();
            d.Run(f, Path.Combine(dir, "dialog.png"));
            f.Close();
        }

        internal static void Capture(Form f, string path)
        {
            var r = f.Bounds;
            using (var bmp = new Bitmap(r.Width, r.Height))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    // captura o dialogo tematico sem bloquear (so para o --snap)
    class ThemedDialogSnap
    {
        public void Run(Form owner, string path)
        {
            var t = new System.Windows.Forms.Timer { Interval = 700 };
            t.Tick += (s, e) =>
            {
                t.Stop();
                var dlg = Application.OpenForms.Cast<Form>().LastOrDefault(x => x is ThemedForm && x != owner && x.Modal);
                if (dlg != null) { dlg.TopMost = true; dlg.Activate(); Application.DoEvents(); Thread.Sleep(300); Program.Capture(dlg, path); dlg.Close(); }
            };
            t.Start();
            ThemedDialog.Ask(owner, "Iniciar missão", "Começar a missão com 29 otimização(ões) selecionada(s)?", "Bora!", "Cancelar");
        }
    }
}
