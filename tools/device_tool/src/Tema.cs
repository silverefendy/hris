using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Tampilan: sudut membulat dan warna pastel per menu. Hanya mengubah tampilan.
    // Matikan tanpa build ulang: atur variabel lingkungan HDT_TANPA_TEMA=1 sebelum membuka aplikasi.
    public static class Tema
    {
        public static bool Aktif = Environment.GetEnvironmentVariable("HDT_TANPA_TEMA") != "1" && TemaPilihan.TemaAktif;

        static readonly Color Teks = Color.FromArgb(0x2B, 0x2B, 0x2B);
        static readonly Color TeksMati = Color.FromArgb(0x9A, 0x9A, 0x9A);
        static readonly Color LatarForm = Color.FromArgb(0xF7, 0xF9, 0xFC);

        static readonly Color[] Palet = new Color[]
        {
            Color.FromArgb(0xDC, 0xEB, 0xFA), // 0 biru muda
            Color.FromArgb(0xDD, 0xF3, 0xE4), // 1 hijau mint
            Color.FromArgb(0xE9, 0xE1, 0xF7), // 2 ungu muda
            Color.FromArgb(0xFF, 0xF1, 0xCC), // 3 krem kuning
            Color.FromArgb(0xFF, 0xE3, 0xD3), // 4 persik
            Color.FromArgb(0xD8, 0xF1, 0xF1), // 5 aqua
            Color.FromArgb(0xFB, 0xE1, 0xE8), // 6 merah muda
            Color.FromArgb(0xE3, 0xE8, 0xEF)  // 7 abu kebiruan
        };

        static readonly Dictionary<string, Color> PetaNama = new Dictionary<string, Color>();

        static Tema()
        {
            PetaNama["karyawan"] = Palet[0];
            PetaNama["log absensi"] = Palet[1];
            PetaNama["mesin"] = Palet[5];
            PetaNama["pengaturan"] = Palet[6];
            PetaNama["info mesin"] = Color.FromArgb(0xEA, 0xF4, 0xD9);
            PetaNama["ringkasan semua"] = Palet[3];
            PetaNama["user di mesin"] = Palet[2];
            PetaNama["sidik jari"] = Palet[4];
            PetaNama["bantuan"] = Palet[7];
            PetaNama["penempatan"] = Palet[3];
            PetaNama["rencana kirim"] = Palet[1];
            PetaNama["aturan"] = Palet[2];
            PetaNama["master user"] = Palet[2];
            PetaNama["shift"] = Palet[4];
            PetaNama["database"] = Palet[7];
        }

        sealed class DataTombol
        {
            public bool Hover;
            public bool Tekan;
            public bool Kustom;
            public Color Warna;
        }

        static readonly ConditionalWeakTable<Control, DataTombol> dataTombol = new ConditionalWeakTable<Control, DataTombol>();
        static readonly ConditionalWeakTable<Control, object> sudah = new ConditionalWeakTable<Control, object>();
        static readonly MethodInfo miSetStyle = typeof(Control).GetMethod("SetStyle", BindingFlags.Instance | BindingFlags.NonPublic);
        internal static bool sudahMulai;

        // Dipanggil satu kali dari Program.Main sebelum Application.Run.
        public static void Mulai()
        {
            if (!Aktif || sudahMulai) { return; }
            sudahMulai = true;
            Application.Idle += delegate
            {
                try
                {
                    if (Application.OpenForms.Count == 0) { return; }
                    List<Form> semua = new List<Form>();
                    for (int i = 0; i < Application.OpenForms.Count; i++) { semua.Add(Application.OpenForms[i]); }
                    foreach (Form f in semua) { PasangForm(f); }
                }
                catch { }
            };
        }

        static void PasangForm(Form f)
        {
            if (Pernah(f)) { return; }
            if (f.BackColor == SystemColors.Control) { f.BackColor = LatarForm; }
            Icon ikonApp = Logo.Ikon();
            if (ikonApp != null) { f.Icon = ikonApp; }
            Terapkan(f);
        }

        static bool Pernah(Control c)
        {
            object o;
            return sudah.TryGetValue(c, out o);
        }

        static void Terapkan(Control c)
        {
            if (Pernah(c)) { return; }
            sudah.Add(c, new object());
            try
            {
                Button b = c as Button;
                if (b != null) { GayaTombol(b); }
                TabControl t = c as TabControl;
                if (t != null) { GayaTab(t); } TemaKontrol.Pasang(c);
            }
            catch { }
            c.ControlAdded += SaatDitambah;
            Control[] anak = new Control[c.Controls.Count];
            c.Controls.CopyTo(anak, 0);
            foreach (Control k in anak) { Terapkan(k); }
        }

        static void SaatDitambah(object sender, ControlEventArgs e)
        {
            try { Terapkan(e.Control); } catch { }
        }

        static void SetGaya(Control c, ControlStyles s, bool nilai)
        {
            if (miSetStyle != null) { miSetStyle.Invoke(c, new object[] { s, nilai }); }
        }

        // ---------- warna ----------
        static Color WarnaTab(string teks)
        {
            string k = (teks ?? "").Trim().ToLowerInvariant();
            Color c;
            if (PetaNama.TryGetValue(k, out c)) { return c; }
            int h = 0;
            foreach (char ch in k) { h += ch; }
            return Palet[h % Palet.Length];
        }

        static Color Gelap(Color c, double f)
        {
            return Color.FromArgb(255, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        static Color Pucat(Color c, double f)
        {
            return Color.FromArgb(255, (int)(c.R + (255 - c.R) * f), (int)(c.G + (255 - c.G) * f), (int)(c.B + (255 - c.B) * f));
        }

        static bool Terang(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 140;
        }

        static Color LatarDari(Control c)
        {
            while (c != null)
            {
                Color k = c.BackColor;
                if (k.A == 255) { return k; }
                c = c.Parent;
            }
            return SystemColors.Control;
        }

        // ---------- bentuk ----------
        static GraphicsPath Bulat(Rectangle r, int rad)
        {
            int d = rad * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static GraphicsPath BulatAtas(Rectangle r, int rad)
        {
            int d = rad * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }

        // ---------- tombol ----------
        static void GayaTombol(Button b)
        {
            if (b.Image != null) { return; }
            DataTombol d = dataTombol.GetOrCreateValue(b);
            Color latar = LatarDari(b.Parent);
            d.Kustom = !b.UseVisualStyleBackColor && b.BackColor != SystemColors.Control && b.BackColor != latar;
            d.Warna = b.BackColor;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseVisualStyleBackColor = false;
            SetGaya(b, ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            b.MouseEnter += delegate { d.Hover = true; b.Invalidate(); };
            b.MouseLeave += delegate { d.Hover = false; d.Tekan = false; b.Invalidate(); };
            b.MouseDown += delegate { d.Tekan = true; b.Invalidate(); };
            b.MouseUp += delegate { d.Tekan = false; b.Invalidate(); };
            b.Paint += GambarTombol;
            b.Invalidate();
        }

        static void GambarTombol(object sender, PaintEventArgs e)
        {
            try
            {
                Button b = (Button)sender;
                DataTombol d = dataTombol.GetOrCreateValue(b);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color latar = LatarDari(b.Parent);
                Color isi, garis, huruf = Teks;

                if (!b.Enabled)
                {
                    isi = Gelap(latar, 0.97);
                    garis = Gelap(latar, 0.90);
                    huruf = TeksMati;
                }
                else
                {
                    Color dasar = d.Kustom ? d.Warna : Gelap(latar, 0.90);
                    double f = d.Tekan ? 0.88 : (d.Hover ? 0.94 : 1.0);
                    isi = Gelap(dasar, f);
                    garis = b.Focused ? Gelap(dasar, 0.55) : Gelap(dasar, 0.80);
                    huruf = Terang(isi) ? Teks : Color.White;
                }

                using (SolidBrush sb = new SolidBrush(latar)) { g.FillRectangle(sb, 0, 0, b.Width, b.Height); }

                Rectangle r = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
                int rad = Math.Min(10, Math.Min(r.Width, r.Height) / 2);
                if (rad < 1) { rad = 1; }
                using (GraphicsPath gp = Bulat(r, rad))
                using (SolidBrush kuas = new SolidBrush(isi))
                using (Pen pena = new Pen(garis))
                {
                    g.FillPath(kuas, gp);
                    g.DrawPath(pena, gp);
                }

                TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(0, 0, b.Width, b.Height), huruf,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.HidePrefix);
            }
            catch { }
        }

        // ---------- tab ----------
        static void GayaTab(TabControl t)
        {
            if (t.Alignment != TabAlignment.Top || t is TabTanpaKepala) { return; }
            SetGaya(t, ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            t.Padding = new Point(18, 7);
            foreach (TabPage p in t.TabPages) { WarnaiHalaman(p); }
            t.ControlAdded += delegate (object s, ControlEventArgs e)
            {
                TabPage tp = e.Control as TabPage;
                if (tp != null) { WarnaiHalaman(tp); }
                t.Invalidate();
            };
            t.SelectedIndexChanged += delegate { t.Invalidate(); };
            t.Paint += GambarTab;
            t.Invalidate();
        }

        static void WarnaiHalaman(TabPage p)
        {
            p.UseVisualStyleBackColor = false;
            p.BackColor = WarnaTab(p.Text);
            p.TextChanged += delegate
            {
                p.BackColor = WarnaTab(p.Text);
                if (p.Parent != null) { p.Parent.Invalidate(); }
            };
        }

        static void GambarTab(object sender, PaintEventArgs e)
        {
            try
            {
                TabControl t = (TabControl)sender;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color latar = LatarDari(t.Parent);
                int tinggi = t.DisplayRectangle.Top;
                if (tinggi > 0)
                {
                    using (SolidBrush sb = new SolidBrush(latar)) { g.FillRectangle(sb, 0, 0, t.Width, tinggi); }
                }

                for (int i = 0; i < t.TabCount; i++)
                {
                    Rectangle rc = t.GetTabRect(i);
                    bool aktif = (i == t.SelectedIndex);
                    Color warna = WarnaTab(t.TabPages[i].Text);
                    if (aktif) { rc = new Rectangle(rc.X, rc.Y, rc.Width, rc.Height + 2); }
                    else { rc = new Rectangle(rc.X + 1, rc.Y + 3, rc.Width - 2, rc.Height - 3); }

                    Color isi = aktif ? warna : Pucat(warna, 0.40);
                    using (GraphicsPath gp = BulatAtas(rc, 9))
                    using (SolidBrush kuas = new SolidBrush(isi))
                    {
                        g.FillPath(kuas, gp);
                        if (!aktif)
                        {
                            using (Pen pena = new Pen(Gelap(warna, 0.88))) { g.DrawPath(pena, gp); }
                        }
                    }
                    TextRenderer.DrawText(g, t.TabPages[i].Text, t.Font, rc, Teks,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.HidePrefix);
                }
            }
            catch { }
        }
    }
}