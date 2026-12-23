using System;
using System.Drawing;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // TabControl yang baris judulnya disembunyikan; perpindahan halaman lewat MenuSamping.
    public class TabTanpaKepala : TabControl
    {
        const int TCM_ADJUSTRECT = 0x1328;

        // Tidak menerima fokus, supaya tombol panah tidak memindahkan halaman diam-diam.
        public TabTanpaKepala() { TabStop = false; }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == TCM_ADJUSTRECT && !DesignMode) { m.Result = (IntPtr)1; return; }
            base.WndProc(ref m);
        }

        // Ctrl+Tab bawaan akan melompati urutan menu samping, jadi dimatikan.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && (e.KeyCode == Keys.Tab || e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown)) { e.Handled = true; return; }
            base.OnKeyDown(e);
        }
    }

    // Satu baris menu yang digambar sendiri (rata kiri, bisa diklik atau dipakai dengan Enter/Spasi).
    class ItemMenu : Control
    {
        public bool Aktif;
        public bool Tautan;
        bool hover;

        public ItemMenu(string teks, int tinggi)
        {
            Text = teks;
            Size = new Size(176, tinggi);
            Margin = new Padding(0, 1, 0, 1);
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); return; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color latar = Aktif ? Color.FromArgb(0xDB, 0xE8, 0xFD) : (hover ? Color.FromArgb(0xE7, 0xEB, 0xF2) : Parent.BackColor);
            using (SolidBrush b = new SolidBrush(latar)) { e.Graphics.FillRectangle(b, ClientRectangle); }
            if (Aktif)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(0x21, 0x60, 0xC4))) { e.Graphics.FillRectangle(b, 0, 0, 3, Height); }
            }
            Color huruf = Aktif ? Color.FromArgb(0x17, 0x4A, 0x9C) : (Tautan ? Color.FromArgb(0x1D, 0x56, 0xB8) : Color.FromArgb(0x1C, 0x24, 0x30));
            using (Font f = new Font(Font, Aktif ? FontStyle.Bold : FontStyle.Regular))
            {
                TextRenderer.DrawText(e.Graphics, Text, f, new Rectangle(12, 0, Width - 12, Height), huruf,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            if (Focused && ShowFocusCues) { ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle); }
        }
    }

    public class MenuSamping : Panel
    {
        readonly TabControl tab;
        readonly FlowLayoutPanel daftar = new FlowLayoutPanel();
        readonly FlowLayoutPanel bawah = new FlowLayoutPanel();

        public MenuSamping(TabControl tabs, string judul)
        {
            tab = tabs;
            Dock = DockStyle.Left;
            Width = 192;
            BackColor = Color.FromArgb(0xF3, 0xF5, 0xF9);

            daftar.Dock = DockStyle.Fill;
            daftar.FlowDirection = FlowDirection.TopDown;
            daftar.WrapContents = false;
            daftar.AutoScroll = true;
            daftar.Padding = new Padding(8, 8, 0, 0);
            bawah.Dock = DockStyle.Bottom;
            bawah.FlowDirection = FlowDirection.TopDown;
            bawah.WrapContents = false;
            bawah.Padding = new Padding(8, 6, 0, 6);
            bawah.Height = 112;

            Label l = new Label();
            l.Text = judul;
            l.AutoSize = true;
            l.Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold);
            l.Margin = new Padding(8, 4, 0, 8);
            daftar.Controls.Add(l);

            Controls.Add(daftar);
            Controls.Add(bawah);
            tab.SelectedIndexChanged += delegate { Tandai(); };
        }

        public void Kelompok(string teks)
        {
            Label l = new Label();
            l.Text = teks;
            l.AutoSize = true;
            l.Font = new Font(Font.FontFamily, 7.5f, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(0x59, 0x64, 0x7A);
            l.Margin = new Padding(9, 12, 0, 3);
            daftar.Controls.Add(l);
        }

        public void Halaman(string teks, TabPage halaman)
        {
            ItemMenu i = new ItemMenu(teks, 34);
            i.Tag = halaman;
            i.Click += delegate { tab.SelectedTab = halaman; Tandai(); };
            daftar.Controls.Add(i);
            Tandai();
        }

        public void Akun(string nama, EventHandler ganti, EventHandler keluar)
        {
            Label l = new Label();
            l.Text = "Masuk sebagai: " + nama;
            l.AutoSize = false;
            l.Size = new Size(176, 30);
            l.Padding = new Padding(8, 6, 0, 0);
            l.AutoEllipsis = true;
            bawah.Controls.Add(l);
            ItemMenu g = new ItemMenu("Ganti kata sandi", 28);
            g.Tautan = true;
            g.Click += ganti;
            bawah.Controls.Add(g);
            ItemMenu k = new ItemMenu("Keluar akun", 28);
            k.Tautan = true;
            k.Click += keluar;
            bawah.Controls.Add(k);
        }

        void Tandai()
        {
            // Sebelum jendela tampil, SelectedTab masih kosong: anggap halaman pertama.
            TabPage dipilih = tab.SelectedTab ?? (tab.TabPages.Count > 0 ? tab.TabPages[0] : null);
            foreach (Control c in daftar.Controls)
            {
                ItemMenu i = c as ItemMenu;
                if (i == null) { continue; }
                bool aktif = i.Tag == dipilih;
                if (i.Aktif != aktif) { i.Aktif = aktif; i.Invalidate(); }
            }
        }
    }
}
