using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Tampilan lanjutan: tabel yang rata dan lembut, kotak teks dan kotak pilihan berbingkai bulat.
    // Hanya mengubah tampilan. Matikan bagian ini saja: HDT_TANPA_KONTROL=1 (tanpa build ulang).
    public static class TemaKontrol
    {
        public static bool Aktif = Environment.GetEnvironmentVariable("HDT_TANPA_KONTROL") != "1" && TemaPilihan.KontrolAktif;

        static readonly Color Garis = Color.FromArgb(0xC3, 0xCD, 0xDA);
        static readonly Color GarisFokus = Color.FromArgb(0x5B, 0x8F, 0xD0);
        static readonly Color HeaderLatar = Color.FromArgb(0xEC, 0xF1, 0xF7);
        static readonly Color Huruf = Color.FromArgb(0x2B, 0x2B, 0x2B);
        static readonly Color GarisGrid = Color.FromArgb(0xE1, 0xE6, 0xED);
        static readonly Color PilihLatar = Color.FromArgb(0x9D, 0xC3, 0xEE);

        static readonly ConditionalWeakTable<Control, List<Control>> bingkai = new ConditionalWeakTable<Control, List<Control>>();
        static readonly ConditionalWeakTable<Control, object> sudah = new ConditionalWeakTable<Control, object>();
        static readonly ConditionalWeakTable<Control, object> ruang = new ConditionalWeakTable<Control, object>();

        public static void Pasang(Control c)
        {
            if (!Aktif) { return; }
            try
            {
                if (c.Parent is DataGridView || c.Parent is UpDownBase) { return; }

                DataGridView g = c as DataGridView;
                if (g != null) { GayaGrid(g); return; }

                TextBox tb = c as TextBox;
                if (tb != null)
                {
                    if (!tb.Multiline) { GayaKotak(tb, 4, 3); }
                    return;
                }

                ComboBox cb = c as ComboBox;
                if (cb != null) { GayaKotak(cb, 2, 2); }
            }
            catch { }
        }

        static void GayaGrid(DataGridView g)
        {
            object o;
            if (sudah.TryGetValue(g, out o)) { return; }
            sudah.Add(g, new object());

            g.EnableHeadersVisualStyles = false;
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Color.White;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = GarisGrid;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            g.ColumnHeadersDefaultCellStyle.BackColor = HeaderLatar;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Huruf;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderLatar;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Huruf;
            g.RowHeadersDefaultCellStyle.BackColor = HeaderLatar;
            g.RowHeadersDefaultCellStyle.ForeColor = Huruf;
            g.RowHeadersDefaultCellStyle.SelectionBackColor = HeaderLatar;
            g.RowHeadersDefaultCellStyle.SelectionForeColor = Huruf;

            g.DefaultCellStyle.SelectionBackColor = PilihLatar;
            g.DefaultCellStyle.SelectionForeColor = Huruf;
        }

        static void GayaKotak(Control k, int dx, int dy)
        {
            Control p = k.Parent;
            if (p == null) { return; }
            object o;
            if (sudah.TryGetValue(k, out o)) { return; }
            sudah.Add(k, new object());
            ruang.Add(k, new int[] { dx, dy });

            TextBox tb = k as TextBox;
            if (tb != null)
            {
                tb.BorderStyle = BorderStyle.None;
                if (tb.BackColor == SystemColors.Window) { tb.BackColor = Color.White; }
            }
            ComboBox cb = k as ComboBox;
            if (cb != null)
            {
                cb.FlatStyle = FlatStyle.Flat;
                if (cb.BackColor == SystemColors.Window) { cb.BackColor = Color.White; }
            }

            List<Control> daftar;
            if (!bingkai.TryGetValue(p, out daftar))
            {
                daftar = new List<Control>();
                bingkai.Add(p, daftar);
                p.Paint += GambarBingkai;
            }
            daftar.Add(k);

            k.GotFocus += delegate { Segar(k); };
            k.LostFocus += delegate { Segar(k); };
            k.SizeChanged += delegate { Segar(k); };
            k.LocationChanged += delegate { Segar(k); };
            k.VisibleChanged += delegate { Segar(k); };
            p.Invalidate();
        }

        static void Segar(Control k)
        {
            try
            {
                Control p = k.Parent;
                if (p != null) { p.Invalidate(); }
            }
            catch { }
        }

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

        static void GambarBingkai(object sender, PaintEventArgs e)
        {
            try
            {
                Control p = (Control)sender;
                List<Control> daftar;
                if (!bingkai.TryGetValue(p, out daftar)) { return; }
                Control[] salinan = daftar.ToArray();
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                foreach (Control k in salinan)
                {
                    if (k.IsDisposed || !k.Visible || k.Parent != p) { continue; }
                    object o;
                    int[] gap = new int[] { 3, 3 };
                    if (ruang.TryGetValue(k, out o)) { gap = (int[])o; }

                    Rectangle r = k.Bounds;
                    r.Inflate(gap[0], gap[1]);
                    r.Width -= 1;
                    r.Height -= 1;
                    if (r.Width < 8 || r.Height < 8) { continue; }

                    using (GraphicsPath gp = Bulat(r, 6))
                    using (SolidBrush kuas = new SolidBrush(k.BackColor))
                    using (Pen pena = new Pen(k.Focused ? GarisFokus : Garis))
                    {
                        g.FillPath(kuas, gp);
                        g.DrawPath(pena, gp);
                    }
                }
            }
            catch { }
        }
    }
}