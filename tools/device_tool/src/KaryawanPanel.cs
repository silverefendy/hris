using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Warna dan tombol seragam untuk tampilan baru.
    public static class Gaya
    {
        public static readonly Color Biru = Color.FromArgb(11, 83, 148);
        public static readonly Color Pilih = Color.FromArgb(214, 230, 247);
        public static readonly Color Oranye = Color.FromArgb(255, 226, 191);
        public static readonly Color Judul = Color.FromArgb(238, 241, 245);

        public static Button Tombol(string teks, int lebar, EventHandler h)
        {
            Button b = new Button();
            b.Text = teks;
            b.Size = new Size(lebar, 30);
            b.Click += h;
            return b;
        }

        // Tabel tanpa double buffering terasa berat saat scroll dan pindah tab; ini hanya mengubah cara menggambar.
        public static void DoubleBufferGrid(DataGridView g)
        {
            try
            {
                System.Reflection.PropertyInfo p = typeof(DataGridView).GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (p != null) { p.SetValue(g, true, null); }
            }
            catch (Exception) { }
        }

        public static void Utama(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Biru;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderColor = Biru;
        }

        public static DataGridView Tabel(string[] judul, int[] bobot)
        {
            DataGridView g = new DataGridView();
            g.ReadOnly = true;
            DoubleBufferGrid(g);
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            NomorBaris.Pasang(g);
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.FixedSingle;
            g.GridColor = Color.FromArgb(228, 232, 237);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Judul;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Judul;
            g.DefaultCellStyle.SelectionBackColor = Pilih;
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText;
            for (int i = 0; i < judul.Length; i++)
            {
                int n = g.Columns.Add("k" + i, judul[i]);
                g.Columns[n].FillWeight = bobot[i];
            }
            return g;
        }
    }

    // Layar Karyawan: satu baris per ID, rincian per mesin di bawah. Hanya membaca database lokal.
    public class KaryawanPanel : Panel
    {
        static readonly string[] NamaSaring = { "Semua", "Nama berbeda", "Tanpa sidik jari", "Hanya 1 mesin", "Arsip" };

        List<Karyawan> semua = new List<Karyawan>(); ComboBox cmbDept; bool mengisiDept; const string SemuaDept = "(Semua department)"; const string TanpaDept = "(tanpa department)";
        SaringKaryawan saring = SaringKaryawan.Semua;
        TextBox txtCari;
        RadioButton[] pilihan = new RadioButton[5];
        DataGridView grid, rinci;
        Label lblInfo, lblRinci;
        bool mengisi;
        string idTerpilih = "";

        public KaryawanPanel(EventHandler ambilUser, EventHandler ambilJari, EventHandler salinHris)
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(8);

            // Baris 1: cari, lalu aksi (utama di depan)
            FlowLayoutPanel baris1 = new FlowLayoutPanel();
            baris1.Dock = DockStyle.Top;
            baris1.Height = 40;
            baris1.WrapContents = false;
            Label lc = new Label();
            lc.Text = "Cari";
            lc.AutoSize = true;
            lc.Margin = new Padding(0, 9, 6, 0);
            txtCari = new TextBox();
            txtCari.Width = 200;
            txtCari.Margin = new Padding(0, 6, 14, 0);
            txtCari.TextChanged += delegate { Isi(); };
            baris1.Controls.Add(lc);
            baris1.Controls.Add(txtCari);
            Button bUser = Gaya.Tombol("Pull user...", 110, ambilUser);
            Gaya.Utama(bUser);
            baris1.Controls.Add(bUser);
            baris1.Controls.Add(Gaya.Tombol("Pull jari...", 100, ambilJari));
            baris1.Controls.Add(Gaya.Tombol("Update master", 120, delegate { BackupJari(); }));
            baris1.Controls.Add(Gaya.Tombol("Pull HRIS...", 110, salinHris));
            baris1.Controls.Add(Lainnya.Tombol(
                "Master user...", (EventHandler)delegate { if (!Peran.Boleh("OnLihatMaster")) return; AuditLog.Kat = "sistem"; using (MasterForm mf = new MasterForm()) { mf.ShowDialog(this); } },
                "Export CSV", (EventHandler)delegate { if (!Peran.Boleh("OnEksporKaryawan")) return; AuditLog.Kat = "sistem"; Ekspor(); },
                "Arsipkan terpilih", (EventHandler)delegate { Arsipkan(true); },
                "Kembalikan dari arsip", (EventHandler)delegate { Arsipkan(false); },
                "Hapus permanen...", (EventHandler)delegate { HapusPermanen(); },
                "Refresh", (EventHandler)delegate { Muat(); }));

            // Baris 2: saringan
            FlowLayoutPanel baris2 = new FlowLayoutPanel();
            baris2.Dock = DockStyle.Top;
            baris2.Height = 36;
            baris2.WrapContents = false;
            Label lt = new Label();
            lt.Text = "Tampilkan:";
            lt.AutoSize = true;
            lt.Margin = new Padding(0, 8, 6, 0);
            baris2.Controls.Add(lt);
            for (int i = 0; i < NamaSaring.Length; i++)
            {
                RadioButton rb = new RadioButton();
                rb.Appearance = Appearance.Button;
                rb.FlatStyle = FlatStyle.Flat;
                rb.TextAlign = ContentAlignment.MiddleCenter;
                rb.Size = new Size(132, 28);
                rb.Text = NamaSaring[i];
                rb.Checked = (i == 0);
                int nomor = i;
                WarnaiSaringan(rb);
                rb.CheckedChanged += delegate
                {
                    WarnaiSaringan(pilihan[nomor]);
                    if (!pilihan[nomor].Checked) return;
                    saring = (SaringKaryawan)nomor;
                    Isi();
                };
                pilihan[i] = rb;
                baris2.Controls.Add(rb);
            }

            Label ld = new Label(); ld.Text = "Department:"; ld.AutoSize = true; ld.Margin = new Padding(14, 8, 6, 0); baris2.Controls.Add(ld);
            cmbDept = new ComboBox(); cmbDept.DropDownStyle = ComboBoxStyle.DropDownList; cmbDept.Width = 220; cmbDept.Margin = new Padding(0, 5, 0, 0);
            cmbDept.Items.Add(SemuaDept); cmbDept.SelectedIndex = 0;
            cmbDept.SelectedIndexChanged += delegate { if (!mengisiDept) { Isi(); } };
            baris2.Controls.Add(cmbDept);
            lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 24;
            lblInfo.TextAlign = ContentAlignment.MiddleLeft;

            grid = Gaya.Tabel(new string[] { "ID", "Nama", "Departemen", "Jml mesin", "Ada di mesin", "Sidik jari", "Jari tersimpan", "Catatan" },
                new int[] { 60, 150, 100, 55, 170, 55, 70, 130 });
            grid.Dock = DockStyle.Fill;
            grid.MultiSelect = true;
            // Klik kanan: menu untuk baris terpilih.
            ContextMenuStrip klik = new ContextMenuStrip();
            klik.ShowImageMargin = false;
            klik.Items.Add("Arsipkan", null, delegate { Arsipkan(true); });
            klik.Items.Add("Kembalikan dari arsip", null, delegate { Arsipkan(false); });
            klik.Items.Add("Hapus permanen...", null, delegate { HapusPermanen(); });
            grid.ContextMenuStrip = klik;
            grid.CellMouseDown += delegate (object o, DataGridViewCellMouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right || e.RowIndex < 0 || grid.Rows[e.RowIndex].Selected) { return; }
                grid.ClearSelection();
                grid.CurrentCell = grid.Rows[e.RowIndex].Cells[0];
                grid.Rows[e.RowIndex].Selected = true;
            };
            grid.SelectionChanged += delegate { TampilRinci(); };
            grid.SortCompare += delegate (object o, DataGridViewSortCompareEventArgs e)
            {
                if (e.Column.Index == 0)
                {
                    e.SortResult = DaftarKaryawan.BandingId(Convert.ToString(e.CellValue1), Convert.ToString(e.CellValue2));
                    e.Handled = true;
                }
            };

            Panel bawah = new Panel();
            bawah.Dock = DockStyle.Bottom;
            bawah.Height = 180;
            lblRinci = new Label();
            lblRinci.Dock = DockStyle.Top;
            lblRinci.Height = 26;
            lblRinci.TextAlign = ContentAlignment.MiddleLeft;
            lblRinci.Font = new Font(Font, FontStyle.Bold);
            rinci = Gaya.Tabel(new string[] { "Mesin", "Nama di mesin", "Privilege", "Status", "Kartu", "Jari", "User diambil" },
                new int[] { 100, 170, 90, 70, 55, 50, 130 });
            rinci.Dock = DockStyle.Fill;
            bawah.Controls.Add(rinci);
            bawah.Controls.Add(lblRinci);

            Splitter garis = new Splitter();
            garis.Dock = DockStyle.Bottom;
            garis.Height = 6;

            // Urutan penambahan menentukan susunan Dock: yang Fill lebih dulu.
            Controls.Add(grid);
            Controls.Add(garis);
            Controls.Add(bawah);
            Controls.Add(lblInfo);
            Controls.Add(baris2);
            Controls.Add(baris1);
        }

        // Saringan yang aktif berwarna gelap agar jelas terlihat.
        static void WarnaiSaringan(RadioButton rb)
        {
            Color gelap = Color.FromArgb(47, 117, 181);
            rb.BackColor = rb.Checked ? gelap : Color.White;
            rb.ForeColor = rb.Checked ? Color.White : Color.Black;
            rb.FlatAppearance.CheckedBackColor = gelap;
        }

        // Salin jari tersimpan (hasil Pull jari) menjadi cadangan di master.
        void BackupJari()
        {
            if (!Peran.Boleh("OnBackupJari") || !Peran.Boleh("OnUbahMaster")) { return; }
            const string judul = "Update master";
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                {
                    byte[] kunci = Brankas.Buka(c);
                    if (kunci == null) { return; }
                    Cursor = Cursors.WaitCursor;
                    MasterLaporan lapId = MasterUser.Hitung(c);
                    HasilTulisMaster id = MasterTulis.Terapkan(c, lapId, false);
                    HasilTemplateMaster coba = TemplateMaster.Terapkan(c, TemplateMaster.Hitung(c, kunci), kunci, false);
                    Cursor = Cursors.Default;
                    if (id.Ditambah == 0 && id.Diperbarui == 0 && coba.Ditambah == 0) { MessageBox.Show(this, "Master sudah terbaru.", judul); return; }
                    string tanya = "ID baru dari mesin: " + id.Ditambah
                        + "\r\nData ID yang diperbarui: " + id.Diperbarui
                        + "\r\nJari baru untuk ID lama: " + coba.Ditambah + " (jari milik ID baru ikut disimpan)"
                        + "\r\n\r\nSimpan ke master? Database dicadangkan dulu.";
                    if (MessageBox.Show(this, tanya, judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
                    Cursor = Cursors.WaitCursor;
                    HdtDatabase.Cadangkan(c, Path.Combine(Path.GetDirectoryName(berkas), "hdt_sebelum_update_master_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sqlite"));
                    HasilTulisMaster hasilId = MasterTulis.Terapkan(c, lapId, true);
                    LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
                    HasilTemplateMaster h = TemplateMaster.Terapkan(c, lap, kunci, true);
                    int belum = lap.DaftarBeda.Count;
                    Cursor = Cursors.Default;
                    AuditLog.Kat = "sidik-jari";
                    AuditLog.Tulis(judul, "ID ditambah " + hasilId.Ditambah + ", diperbarui " + hasilId.Diperbarui + ", jari ditambah " + h.Ditambah);
                    MessageBox.Show(this, "Selesai.\r\n\r\nID ditambah: " + hasilId.Ditambah
                        + "\r\nID diperbarui: " + hasilId.Diperbarui
                        + "\r\nJari ditambah: " + h.Ditambah
                        + "\r\nID konflik (lihat Master user): " + hasilId.Konflik
                        + "\r\nJari berbeda antar mesin: " + belum + " (lihat Pilih jari berbeda)", judul);
                }
                Muat();
            }
            catch (Exception ex) { MessageBox.Show(this, "Update master gagal: " + ex.Message, judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { Cursor = Cursors.Default; }
        }

        List<Karyawan> Terpilih()
        {
            List<Karyawan> l = new List<Karyawan>();
            foreach (DataGridViewRow r in grid.SelectedRows) { if (r.Tag != null) { l.Add((Karyawan)r.Tag); } }
            return l;
        }

        void Arsipkan(bool arsip)
        {
            if (!Peran.Boleh("OnArsipKaryawan")) { return; }
            List<Karyawan> l = Terpilih().FindAll(delegate (Karyawan k) { return k.Diarsipkan != arsip; });
            if (l.Count == 0) { MessageBox.Show(this, arsip ? "Pilih karyawan yang belum diarsipkan." : "Buka saringan Arsip, lalu pilih karyawannya.", "Arsip karyawan"); return; }
            if (MessageBox.Show(this, (arsip ? "Arsipkan " : "Kembalikan ") + l.Count + " karyawan?", "Arsip karyawan",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
            try { ArsipKaryawan.Atur(l, arsip); }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, "Arsip karyawan"); }
            Muat();
        }

        void HapusPermanen()
        {
            if (!Peran.Boleh("OnHapusKaryawan")) { return; }
            List<Karyawan> l = Terpilih();
            if (l.Count == 0) { return; }
            string contoh = "";
            for (int i = 0; i < l.Count && i < 8; i++) { contoh += "\r\n  " + l[i].Id + "  " + l[i].Nama; }
            if (l.Count > 8) { contoh += "\r\n  ... dan " + (l.Count - 8) + " lainnya"; }
            string pesan = "Hapus permanen " + l.Count + " karyawan dari aplikasi?" + contoh
                + "\r\n\r\nSidik jari tersimpan dan data master ikut terhapus. Log absensi tetap ada."
                + "\r\nMesin TIDAK diubah. Bila user masih ada di mesin, ia masuk lagi saat Pull user."
                + "\r\nDatabase dicadangkan dulu.";
            if (MessageBox.Show(this, pesan, "Hapus permanen", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            try { ArsipKaryawan.HapusPermanen(l); }
            catch (Exception ex) { MessageBox.Show(this, "Gagal, tidak ada data yang dihapus: " + ex.Message, "Hapus permanen"); }
            Muat();
        }

        public void Muat()
        {
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                if (!File.Exists(berkas)) { semua = new List<Karyawan>(); }
                else
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(berkas)) { semua = DaftarKaryawan.Muat(c); }
                }
                int[] n = new int[NamaSaring.Length];
                foreach (Karyawan k in semua)
                {
                    for (int i = 0; i < n.Length; i++) { if (DaftarKaryawan.Cocok(k, (SaringKaryawan)i, "")) n[i]++; }
                }
                for (int i = 0; i < n.Length; i++) { pilihan[i].Text = NamaSaring[i] + " (" + n[i] + ")"; } IsiDaftarDept();
                Isi();
            }
            catch (Exception ex)
            {
                lblInfo.Text = "Gagal memuat daftar karyawan: " + ex.Message;
            }
        }

        void Isi()
        {
            mengisi = true;
            string ingat = idTerpilih;
            grid.SuspendLayout();
            // Urutan kolom pilihan pengguna dilepas dulu, lalu diterapkan lagi setelah baris diisi.
            DataGridViewColumn urut = grid.SortedColumn;
            ListSortDirection arah = grid.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            if (urut != null)
            {
                urut.SortMode = DataGridViewColumnSortMode.NotSortable;
                urut.SortMode = DataGridViewColumnSortMode.Automatic;
            }
            grid.Rows.Clear();
            List<DataGridViewRow> baris = new List<DataGridViewRow>();
            foreach (Karyawan k in semua)
            {
                if (!CocokDept(k)) continue;
                if (!DaftarKaryawan.Cocok(k, saring, txtCari.Text)) continue;
                DataGridViewRow r = new DataGridViewRow();
                r.CreateCells(grid, k.Id, k.Nama, k.Departemen, k.Rincian.Count, k.DaftarMesin, k.TeksJari, k.JariTersimpan, k.Catatan);
                r.Tag = k;
                if (k.NamaBeda || k.TanpaJari) r.Cells[7].Style.BackColor = Gaya.Oranye;
                baris.Add(r);
            }
            grid.Rows.AddRange(baris.ToArray());
            if (urut != null) grid.Sort(urut, arah);
            grid.ResumeLayout();
            grid.ClearSelection();
            DataGridViewRow pilih = null;
            foreach (DataGridViewRow r in grid.Rows) { if (((Karyawan)r.Tag).Id == ingat) { pilih = r; break; } }
            if (pilih == null && grid.Rows.Count > 0) pilih = grid.Rows[0];
            if (pilih != null)
            {
                grid.CurrentCell = pilih.Cells[0];
                pilih.Selected = true;
            }
            mengisi = false;
            lblInfo.Text = semua.Count == 0
                ? "Belum ada data. Klik \"Pull user\" (butuh peran manager ke atas)."
                : "Menampilkan " + grid.Rows.Count + " dari " + semua.Count + " ID.   Tanda ? pada Sidik jari = template mesin itu belum diambil.";
            TampilRinci();
        }

        bool CocokDept(Karyawan k)
        {
            if (cmbDept == null) { return true; }
            string p = cmbDept.SelectedItem as string;
            if (p == null || p == SemuaDept) { return true; }
            if (p == TanpaDept) { return k.Departemen.Length == 0; }
            return string.Equals(k.Departemen, p, StringComparison.OrdinalIgnoreCase);
        }

        // Daftar department dibangun dari data yang sudah dimuat; pilihan lama dipertahankan bila masih ada.
        void IsiDaftarDept()
        {
            string lama = cmbDept.SelectedItem as string;
            SortedDictionary<string, int> hit = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int kosong = 0;
            foreach (Karyawan k in semua)
            {
                if (k.Departemen.Length == 0) { kosong++; continue; }
                int n;
                hit.TryGetValue(k.Departemen, out n);
                hit[k.Departemen] = n + 1;
            }
            mengisiDept = true;
            cmbDept.Items.Clear();
            cmbDept.Items.Add(SemuaDept);
            foreach (string d in hit.Keys) { cmbDept.Items.Add(d); }
            if (kosong > 0) { cmbDept.Items.Add(TanpaDept); }
            int idx = lama == null ? 0 : cmbDept.Items.IndexOf(lama);
            cmbDept.SelectedIndex = idx < 0 ? 0 : idx;
            mengisiDept = false;
        }

        void TampilRinci()
        {
            if (mengisi) return;
            rinci.Rows.Clear();
            if (grid.CurrentRow == null || grid.CurrentRow.Tag == null)
            {
                lblRinci.Text = "Rincian per mesin";
                return;
            }
            Karyawan k = (Karyawan)grid.CurrentRow.Tag;
            idTerpilih = k.Id;
            lblRinci.Text = k.Id + "  " + k.Nama + "  -  rincian per mesin";
            foreach (RincianMesin m in k.Rincian)
            {
                int n = rinci.Rows.Add(m.Mesin, m.Nama, NamaPrivilege(m.Privilege), m.Aktif ? "Aktif" : "Nonaktif",
                    m.AdaKartu ? "Ada" : "Tidak", m.Jari < 0 ? "?" : m.Jari.ToString(), m.Diambil);
                if (k.NamaBeda && DaftarKaryawan.Samakan(m.Nama) != DaftarKaryawan.Samakan(k.Nama))
                    rinci.Rows[n].Cells[1].Style.BackColor = Gaya.Oranye;
            }
            rinci.ClearSelection();
        }

        static string NamaPrivilege(int p)
        {
            switch (p)
            {
                case 0: return "User";
                case 1: return "Enroller";
                case 2: return "Admin";
                case 3: return "Super admin";
            }
            return p.ToString();
        }

        void Ekspor()
        {
            List<Karyawan> tampil = new List<Karyawan>();
            foreach (DataGridViewRow r in grid.Rows) tampil.Add((Karyawan)r.Tag);
            if (tampil.Count == 0) { MessageBox.Show("Tidak ada baris untuk diekspor.", "Export CSV"); return; }
            if (MessageBox.Show("Berkas CSV berisi data pribadi karyawan. Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Export CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Ekspor daftar karyawan";
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = "karyawan_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, DaftarKaryawan.Csv(tampil), new UTF8Encoding(true));
                    AuditLog.Tulis("Ekspor karyawan", tampil.Count + " baris");
                    MessageBox.Show("Selesai:\r\n" + dlg.FileName, "Export CSV");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menyimpan: " + ex.Message, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
