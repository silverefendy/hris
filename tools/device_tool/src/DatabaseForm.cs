using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Penampil database lokal (hanya baca), per halaman. Data diambil per halaman dengan LIMIT/OFFSET,
    // Cari dan urutan dikerjakan SQLite atas SELURUH tabel (bukan hanya baris yang tampil).
    public class DatabaseForm : Form
    {
        static readonly string[] Objek = { "v_karyawan_lokal", "induk_aplikasi_lama", "user_mesin", "mesin", "tarikan_log", "log_absensi", "jadwal_shift", "aturan_shift", "salin_shift" };
        static readonly int[] UkuranHalaman = { 100, 200, 500, 1000 };

        ComboBox cmb, cmbUkuran;
        TextBox txtCari, txtHal;
        DataGridView grid;
        Label lblInfo, lblHal;
        CheckBox chkKosong;
        Button btnAwal, btnSebelum, btnBerikut, btnAkhir;
        Timer jeda;
        string berkasDb;
        string objekAktif = "";
        List<string> kolom = new List<string>();
        Dictionary<string, bool> kolomIsi = new Dictionary<string, bool>(StringComparer.Ordinal);
        string urutKolom = "";
        bool urutNaik = true;
        long total;
        int halaman = 1;
        int jumlahHalaman = 1;
        int ukuran = 200;
        bool sibuk;

        public DatabaseForm()
        {
            Text = "Database lokal (hanya baca)";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1000, 560);
            MinimumSize = new Size(760, 400);
            berkasDb = global::HrisDeviceTool.Data.HdtDatabase.BerkasDefault();

            Panel atas = new Panel();
            atas.Dock = DockStyle.Top;
            atas.Height = 40;
            Label l1 = new Label();
            l1.Text = "Tabel:";
            l1.Location = new Point(10, 13);
            l1.AutoSize = true;
            cmb = new ComboBox();
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb.Location = new Point(55, 9);
            cmb.Width = 180;
            foreach (string o in Objek) { cmb.Items.Add(o); }
            Label l2 = new Label();
            l2.Text = "Cari:";
            l2.Location = new Point(250, 13);
            l2.AutoSize = true;
            txtCari = new TextBox();
            txtCari.Location = new Point(285, 9);
            txtCari.Width = 220;
            chkKosong = new CheckBox();
            chkKosong.Text = "Sembunyikan kolom kosong";
            chkKosong.Checked = true;
            chkKosong.AutoSize = true;
            chkKosong.Location = new Point(520, 11);
            Label l3 = new Label();
            l3.Text = "Baris/halaman:";
            l3.Location = new Point(730, 13);
            l3.AutoSize = true;
            cmbUkuran = new ComboBox();
            cmbUkuran.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbUkuran.Location = new Point(820, 9);
            cmbUkuran.Width = 70;
            foreach (int u in UkuranHalaman) { cmbUkuran.Items.Add(u.ToString(CultureInfo.InvariantCulture)); }
            cmbUkuran.SelectedIndex = 1;
            atas.Controls.Add(l1);
            atas.Controls.Add(cmb);
            atas.Controls.Add(l2);
            atas.Controls.Add(txtCari);
            atas.Controls.Add(chkKosong);
            atas.Controls.Add(l3);
            atas.Controls.Add(cmbUkuran);

            Panel nav = new Panel();
            nav.Dock = DockStyle.Bottom;
            nav.Height = 36;
            btnAwal = Tombol("<<", 10, 60);
            btnSebelum = Tombol("<", 76, 60);
            lblHal = new Label();
            lblHal.Text = "Halaman";
            lblHal.AutoSize = true;
            lblHal.Location = new Point(150, 10);
            txtHal = new TextBox();
            txtHal.Location = new Point(205, 6);
            txtHal.Width = 60;
            txtHal.TextAlign = HorizontalAlignment.Center;
            btnBerikut = Tombol(">", 275, 60);
            btnAkhir = Tombol(">>", 341, 60);
            lblInfo = new Label();
            lblInfo.Location = new Point(415, 10);
            lblInfo.AutoSize = true;
            nav.Controls.Add(btnAwal);
            nav.Controls.Add(btnSebelum);
            nav.Controls.Add(lblHal);
            nav.Controls.Add(txtHal);
            nav.Controls.Add(btnBerikut);
            nav.Controls.Add(btnAkhir);
            nav.Controls.Add(lblInfo);

            Panel bawah = new Panel();
            bawah.Dock = DockStyle.Bottom;
            bawah.Height = 40;
            Button btnEkspor = new Button();
            btnEkspor.Text = "Ekspor CSV (semua yang cocok)";
            btnEkspor.Size = new Size(210, 28);
            btnEkspor.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnEkspor.Location = new Point(ClientSize.Width - 330, 6);
            btnEkspor.Click += delegate { Ekspor(); };
            Button btnTutup = new Button();
            btnTutup.Text = "Tutup";
            btnTutup.Size = new Size(100, 28);
            btnTutup.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTutup.Location = new Point(ClientSize.Width - 120, 6);
            btnTutup.Click += delegate { Close(); };
            bawah.Controls.Add(btnEkspor);
            bawah.Controls.Add(btnTutup);

            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            NomorBaris.Pasang(grid, delegate { return (long)(halaman - 1) * ukuran; });
            grid.RowHeadersWidth = 64;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            DoubleBuf(grid);

            Controls.Add(grid);
            Controls.Add(nav);
            Controls.Add(bawah);
            Controls.Add(atas);

            jeda = new Timer();
            jeda.Interval = 400;
            jeda.Tick += delegate { jeda.Stop(); halaman = 1; MuatHalaman(); };

            cmb.SelectedIndexChanged += delegate { if (!sibuk) { GantiTabel(); } };
            cmbUkuran.SelectedIndexChanged += delegate
            {
                if (sibuk) { return; }
                ukuran = UkuranHalaman[cmbUkuran.SelectedIndex];
                halaman = 1;
                MuatHalaman();
            };
            txtCari.TextChanged += delegate { jeda.Stop(); jeda.Start(); };
            chkKosong.CheckedChanged += delegate { AturKolom(); };
            btnAwal.Click += delegate { Ke(1); };
            btnSebelum.Click += delegate { Ke(halaman - 1); };
            btnBerikut.Click += delegate { Ke(halaman + 1); };
            btnAkhir.Click += delegate { Ke(jumlahHalaman); };
            txtHal.KeyDown += delegate (object o, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) { return; }
                int n;
                if (int.TryParse(txtHal.Text.Trim(), out n)) { Ke(n); }
                e.Handled = true;
                e.SuppressKeyPress = true;
            };
            grid.ColumnHeaderMouseClick += delegate (object o, DataGridViewCellMouseEventArgs e)
            {
                string k = grid.Columns[e.ColumnIndex].Name;
                if (urutKolom == k) { urutNaik = !urutNaik; }
                else { urutKolom = k; urutNaik = true; }
                halaman = 1;
                MuatHalaman();
            };
            cmb.SelectedIndex = 0;
        }

        static Button Tombol(string teks, int x, int w)
        {
            Button b = new Button();
            b.Text = teks;
            b.Location = new Point(x, 4);
            b.Size = new Size(w, 28);
            return b;
        }

        static void DoubleBuf(DataGridView g)
        {
            try
            {
                System.Reflection.PropertyInfo p = typeof(DataGridView).GetProperty("DoubleBuffered",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (p != null) { p.SetValue(g, true, null); }
            }
            catch (Exception) { }
        }

        void Ke(int n)
        {
            if (n < 1) { n = 1; }
            if (n > jumlahHalaman) { n = jumlahHalaman; }
            if (n == halaman) { txtHal.Text = halaman.ToString(CultureInfo.InvariantCulture); return; }
            halaman = n;
            MuatHalaman();
        }

        void GantiTabel()
        {
            objekAktif = (string)cmb.SelectedItem;
            urutKolom = "";
            urutNaik = true;
            halaman = 1;
            kolom = new List<string>();
            Cursor = Cursors.WaitCursor;
            try
            {
                using (SQLiteConnection c = global::HrisDeviceTool.Data.HdtDatabase.Buka(berkasDb))
                {
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT * FROM [" + objekAktif + "] LIMIT 0", c))
                    using (SQLiteDataReader r = cmd.ExecuteReader())
                    {
                        for (int i = 0; i < r.FieldCount; i++) { kolom.Add(r.GetName(i)); }
                    }
                    foreach (string k in kolom)
                    {
                        string kunci = objekAktif + "|" + k;
                        if (kolomIsi.ContainsKey(kunci)) { continue; }
                        using (SQLiteCommand cmd = new SQLiteCommand("SELECT 1 FROM [" + objekAktif + "] WHERE [" + k + "] IS NOT NULL AND TRIM(CAST([" + k + "] AS TEXT)) <> '' LIMIT 1", c))
                        {
                            kolomIsi[kunci] = cmd.ExecuteScalar() != null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membuka tabel: " + ex.Message, "Database lokal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            MuatHalaman();
        }

        string SusunSaring(SQLiteCommand cmd)
        {
            string q = txtCari.Text.Trim();
            if (q.Length == 0 || kolom.Count == 0) { return ""; }
            List<string> bagian = new List<string>();
            foreach (string k in kolom) { bagian.Add("CAST([" + k + "] AS TEXT) LIKE @q ESCAPE '\\'"); }
            string pola = "%" + q.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            cmd.Parameters.AddWithValue("@q", pola);
            return " WHERE " + string.Join(" OR ", bagian.ToArray());
        }

        string SusunUrut()
        {
            if (urutKolom.Length == 0 || !kolom.Contains(urutKolom)) { return ""; }
            string arah = urutNaik ? "ASC" : "DESC";
            return " ORDER BY CAST([" + urutKolom + "] AS REAL) " + arah + ", [" + urutKolom + "] " + arah;
        }

        void MuatHalaman()
        {
            if (objekAktif.Length == 0) { return; }
            Cursor = Cursors.WaitCursor;
            try
            {
                DataTable t = new DataTable();
                using (SQLiteConnection c = global::HrisDeviceTool.Data.HdtDatabase.Buka(berkasDb))
                {
                    using (SQLiteCommand cmd = new SQLiteCommand(c))
                    {
                        string where = SusunSaring(cmd);
                        cmd.CommandText = "SELECT COUNT(*) FROM [" + objekAktif + "]" + where;
                        total = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                    jumlahHalaman = (int)Math.Max(1, (total + ukuran - 1) / ukuran);
                    if (halaman > jumlahHalaman) { halaman = jumlahHalaman; }
                    if (halaman < 1) { halaman = 1; }
                    using (SQLiteCommand cmd = new SQLiteCommand(c))
                    {
                        string where = SusunSaring(cmd);
                        cmd.CommandText = "SELECT * FROM [" + objekAktif + "]" + where + SusunUrut() + " LIMIT @n OFFSET @o";
                        cmd.Parameters.AddWithValue("@n", ukuran);
                        cmd.Parameters.AddWithValue("@o", (long)(halaman - 1) * ukuran);
                        using (SQLiteDataAdapter da = new SQLiteDataAdapter(cmd)) { da.Fill(t); }
                    }
                }
                grid.SuspendLayout();
                grid.DataSource = t;
                foreach (DataGridViewColumn gc in grid.Columns)
                {
                    gc.SortMode = DataGridViewColumnSortMode.Programmatic;
                    gc.HeaderCell.SortGlyphDirection = SortOrder.None;
                }
                if (urutKolom.Length > 0 && grid.Columns.Contains(urutKolom))
                {
                    grid.Columns[urutKolom].HeaderCell.SortGlyphDirection = urutNaik ? SortOrder.Ascending : SortOrder.Descending;
                }
                AturKolom();
                grid.ResumeLayout();
                TampilNav();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membuka database: " + ex.Message, "Database lokal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        void TampilNav()
        {
            txtHal.Text = halaman.ToString(CultureInfo.InvariantCulture);
            btnAwal.Enabled = halaman > 1;
            btnSebelum.Enabled = halaman > 1;
            btnBerikut.Enabled = halaman < jumlahHalaman;
            btnAkhir.Enabled = halaman < jumlahHalaman;
            long dari = total == 0 ? 0 : (long)(halaman - 1) * ukuran + 1;
            long sampai = Math.Min(total, (long)halaman * ukuran);
            bool cari = txtCari.Text.Trim().Length > 0;
            lblInfo.Text = "dari " + jumlahHalaman.ToString("N0") + "   |   baris " + dari.ToString("N0") + "-" + sampai.ToString("N0")
                + " dari " + total.ToString("N0") + (cari ? " (hasil cari, seluruh tabel)" : "");
        }

        void AturKolom()
        {
            if (grid.Columns.Count == 0) { return; }
            bool sembunyi = chkKosong.Checked;
            foreach (DataGridViewColumn gc in grid.Columns)
            {
                bool isi;
                if (!kolomIsi.TryGetValue(objekAktif + "|" + gc.Name, out isi)) { isi = true; }
                gc.Visible = isi || !sembunyi;
            }
        }

        static string Q(string s)
        {
            if (s == null) { s = ""; }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        void Ekspor()
        {
            if (total == 0)
            {
                MessageBox.Show("Tidak ada baris untuk diekspor.", "Ekspor CSV");
                return;
            }
            if (MessageBox.Show("Ekspor SEMUA " + total.ToString("N0") + " baris yang cocok (bukan hanya halaman ini) dari tabel " + objekAktif + ".\r\n\r\n"
                + "Berkas CSV berisi data pribadi karyawan. Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Ekspor CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) { return; }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Ekspor ke CSV";
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = objekAktif + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                Cursor = Cursors.WaitCursor;
                try
                {
                    long n = 0;
                    using (SQLiteConnection c = global::HrisDeviceTool.Data.HdtDatabase.Buka(berkasDb))
                    using (SQLiteCommand cmd = new SQLiteCommand(c))
                    {
                        string where = SusunSaring(cmd);
                        cmd.CommandText = "SELECT * FROM [" + objekAktif + "]" + where + SusunUrut();
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        using (StreamWriter w = new StreamWriter(dlg.FileName, false, new UTF8Encoding(true)))
                        {
                            List<string> judul = new List<string>();
                            for (int i = 0; i < r.FieldCount; i++) { judul.Add(Q(r.GetName(i))); }
                            w.WriteLine(string.Join(",", judul.ToArray()));
                            while (r.Read())
                            {
                                List<string> nilai = new List<string>();
                                for (int i = 0; i < r.FieldCount; i++) { nilai.Add(Q(r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture))); }
                                w.WriteLine(string.Join(",", nilai.ToArray()));
                                n++;
                            }
                        }
                    }
                    AuditLog.Tulis("Ekspor database", objekAktif + ": " + n + " baris");
                    Cursor = Cursors.Default;
                    MessageBox.Show("Selesai (" + n.ToString("N0") + " baris):\r\n" + dlg.FileName, "Ekspor CSV");
                }
                catch (Exception ex)
                {
                    Cursor = Cursors.Default;
                    MessageBox.Show("Gagal mengekspor: " + ex.Message, "Ekspor CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
