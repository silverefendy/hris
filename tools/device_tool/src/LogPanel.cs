using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Layar lihat log absensi dari database lokal: Rincian, Rekap, Status mesin. Hanya membaca.
    public class LogPanel : Panel
    {
        const int BatasRincian = 5000;
        DateTimePicker dtDari, dtSampai;
        ComboBox cmbMesin;
        TextBox txtCari;
        CheckBox chkNol;
        Label lblPeringatan, lblInfo;
        TabControl sub;
        DataGridView gRincian, gRekap, gStatus;
        DataGridView gHarian;
        CheckBox chkLibur;
        CheckBox chkBelumTap;
        ComboBox cmbDept, cmbGrup;
        Dictionary<string, string> polaOrang = new Dictionary<string, string>(StringComparer.Ordinal);
        bool isiFilter;
        const string SemuaDept = "Semua department";
        const string TanpaDept = "(tanpa department)";
        const string SemuaGrup = "Semua grup";
        const string TanpaGrup = "(tanpa grup)";
        List<BarisHarian> harian = new List<BarisHarian>();
        List<BarisHarian> harianTampil = new List<BarisHarian>();
        bool harianKotor = true;
        string stampMuat = "";
        const int BatasHarian = 2000;
        int hSortKol = -1;
        bool hSortNaik = true;
        CheckBox chkAbsen;
        long jadwalAda;
        List<RincianTap> rincian = new List<RincianTap>();
        List<RekapOrang> rekap = new List<RekapOrang>();
        List<RincianTap> rincianTampil = new List<RincianTap>();
        List<RekapOrang> rekapTampil = new List<RekapOrang>();
        Dictionary<string, Karyawan> orang = new Dictionary<string, Karyawan>(StringComparer.Ordinal);
        bool sibuk;

        public LogPanel()
        {
            Panel b1 = new Panel();
            b1.Dock = DockStyle.Top;
            b1.Height = 36;
            Panel b2 = new Panel();
            b2.Dock = DockStyle.Top;
            b2.Height = 92;
            b2.Visible = false;

            b1.Controls.Add(Lbl("Dari", 0, 9));
            dtDari = Tgl(34, 5);
            b1.Controls.Add(dtDari);
            b1.Controls.Add(Lbl("Sampai", 160, 9));
            dtSampai = Tgl(210, 5);
            b1.Controls.Add(dtSampai);
            ContextMenuStrip mnuPeriode = new ContextMenuStrip();
            mnuPeriode.Items.Add("Bulan ini", null, delegate { Rentang(0); });
            mnuPeriode.Items.Add("Bulan lalu", null, delegate { Rentang(1); });
            mnuPeriode.Items.Add("7 hari terakhir", null, delegate { Rentang(2); });
            b1.Controls.Add(Tbl("Periode \u25BE", 332, 100, delegate (object o, EventArgs e) { mnuPeriode.Show((Control)o, 0, ((Control)o).Height); }));
            b1.Controls.Add(Lbl("Cari", 446, 9));
            txtCari = new TextBox();
            txtCari.Location = new Point(480, 5);
            txtCari.Width = 200;
            b1.Controls.Add(txtCari);
            Button tblFilter = Tbl("Filter \u25BE", 692, 100, delegate { b2.Visible = !b2.Visible; });
            b1.Controls.Add(tblFilter);
            b1.Controls.Add(Tbl("Refresh", 798, 90, delegate { Muat(); }));
            b1.Controls.Add(Tbl("Export CSV", 894, 100, delegate { if (!Peran.Boleh("OnEksporLog")) return; AuditLog.Kat = "tarik-log"; Ekspor(); }));

            b2.Controls.Add(Lbl("Mesin", 0, 9));
            cmbMesin = new ComboBox();
            cmbMesin.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMesin.Location = new Point(85, 5);
            cmbMesin.Width = 170;
            b2.Controls.Add(cmbMesin);
            chkNol = new CheckBox();
            chkNol.Text = "Hanya yang tidak pernah tap";
            chkNol.AutoSize = true;
            chkNol.Location = new Point(270, 8);
            b2.Controls.Add(chkNol);

            b2.Controls.Add(Lbl("Department", 0, 39));
            cmbDept = new ComboBox();
            cmbDept.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDept.Location = new Point(85, 35);
            cmbDept.Width = 260;
            cmbDept.DropDownWidth = 420;
            cmbDept.Items.Add(SemuaDept);
            cmbDept.SelectedIndex = 0;
            b2.Controls.Add(cmbDept);
            b2.Controls.Add(Lbl("Grup (pola)", 360, 39));
            cmbGrup = new ComboBox();
            cmbGrup.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGrup.Location = new Point(440, 35);
            cmbGrup.Width = 220;
            cmbGrup.DropDownWidth = 320;
            cmbGrup.Items.Add(SemuaGrup);
            cmbGrup.SelectedIndex = 0;
            b2.Controls.Add(cmbGrup);

            b2.Controls.Add(Lbl("Tab Harian:", 0, 68));
            chkLibur = new CheckBox();
            chkLibur.Text = "Sembunyikan libur";
            chkLibur.AutoSize = true;
            chkLibur.Checked = true;
            chkLibur.Location = new Point(85, 66);
            b2.Controls.Add(chkLibur);
            chkAbsen = new CheckBox();
            chkAbsen.Text = "Sembunyikan tidak hadir";
            chkAbsen.AutoSize = true;
            chkAbsen.Checked = true;
            chkAbsen.Location = new Point(240, 66);
            b2.Controls.Add(chkAbsen);
            chkBelumTap = new CheckBox();
            chkBelumTap.Text = "Sembunyikan belum ada tap";
            chkBelumTap.AutoSize = true;
            chkBelumTap.Checked = true;
            chkBelumTap.Location = new Point(420, 66);
            b2.Controls.Add(chkBelumTap);

            EventHandler hitungFilter = delegate
            {
                int n = (cmbMesin.SelectedIndex > 0 ? 1 : 0) + (cmbDept.SelectedIndex > 0 ? 1 : 0) + (cmbGrup.SelectedIndex > 0 ? 1 : 0) + (chkNol.Checked ? 1 : 0);
                tblFilter.Text = n > 0 ? "Filter (" + n + ") \u25BE" : "Filter \u25BE";
            };
            cmbMesin.SelectedIndexChanged += hitungFilter;
            cmbDept.SelectedIndexChanged += hitungFilter;
            cmbGrup.SelectedIndexChanged += hitungFilter;
            chkNol.CheckedChanged += hitungFilter;

            lblPeringatan = new Label();
            lblPeringatan.Dock = DockStyle.Top;
            lblPeringatan.Height = 22;
            lblPeringatan.TextAlign = ContentAlignment.MiddleLeft;
            lblPeringatan.AutoEllipsis = true;
            lblPeringatan.UseMnemonic = false;
            lblPeringatan.Cursor = Cursors.Hand;
            lblPeringatan.Click += delegate { sub.SelectedIndex = 2; };
            lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 22;
            lblInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblInfo.AutoEllipsis = true;
            lblInfo.UseMnemonic = false;

            sub = new TabControl();
            sub.Dock = DockStyle.Fill;
            TabPage t1 = new TabPage("Rincian");
            gRincian = Gaya.Tabel(new string[] { "ID", "Nama", "Departemen", "Waktu", "Mesin", "Verifikasi", "Status", "Workcode" },
                new int[] { 50, 140, 100, 130, 90, 90, 50, 60 });
            gRincian.Dock = DockStyle.Fill;
            DoubleBuf(gRincian);
            UrutAngka(gRincian, 0, 5, 6, 7);
            t1.Controls.Add(gRincian);
            TabPage t2 = new TabPage("Rekap");
            gRekap = Gaya.Tabel(new string[] { "ID", "Nama", "Departemen", "Jumlah tap", "Hari hadir", "Tap terakhir", "Catatan" },
                new int[] { 50, 150, 110, 60, 60, 130, 150 });
            gRekap.Dock = DockStyle.Fill;
            DoubleBuf(gRekap);
            UrutAngka(gRekap, 0, 3, 4);
            t2.Controls.Add(gRekap);
            TabPage t3 = new TabPage("Status mesin");
            gStatus = Gaya.Tabel(new string[] { "Mesin", "Tap di database", "Tap terbaru", "Terakhir ditarik", "Log di mesin", "Kapasitas", "Terpakai", "Selisih jam (dtk)", "Info diambil", "Peringatan" },
                new int[] { 80, 60, 120, 120, 60, 60, 55, 60, 120, 200 });
            gStatus.Dock = DockStyle.Fill;
            UrutAngka(gStatus, 1, 4, 5);
            t3.Controls.Add(gStatus);
            sub.TabPages.Add(t1);
            sub.TabPages.Add(t2);
            sub.TabPages.Add(t3);
            TabPage t4 = new TabPage("Harian");
            gHarian = Gaya.Tabel(new string[] { "Tanggal", "ID", "Nama", "Departemen", "Shift", "Masuk", "Pulang", "Mesin masuk", "Mesin pulang", "Durasi", "Telat (mnt)", "Pulang cepat (mnt)", "Status", "Catatan" },
                new int[] { 80, 50, 140, 100, 120, 80, 80, 90, 90, 55, 80, 120, 90, 280 });
            gHarian.Dock = DockStyle.Fill;
            DoubleBuf(gHarian);
            gHarian.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            gHarian.ColumnHeadersHeight = 40;
            gHarian.AllowUserToAddRows = false;
            foreach (DataGridViewColumn kolom in gHarian.Columns) { kolom.SortMode = DataGridViewColumnSortMode.Programmatic; }
            gHarian.VirtualMode = true;
            gHarian.CellValueNeeded += delegate (object o, DataGridViewCellValueEventArgs e) { e.Value = NilaiHarian(e.RowIndex, e.ColumnIndex); };
            gHarian.CellFormatting += delegate (object o, DataGridViewCellFormattingEventArgs e) { WarnaSelHarian(e); };
            gHarian.ColumnHeaderMouseClick += delegate (object o, DataGridViewCellMouseEventArgs e) { UrutHarian(e.ColumnIndex); };
            UrutAngka(gHarian, 1, 10, 11);
            t4.Controls.Add(gHarian);
            sub.TabPages.Add(t4);

            // Urutan penambahan menentukan susunan Dock: yang Fill lebih dulu.
            Controls.Add(sub);
            Controls.Add(lblInfo);
            Controls.Add(lblPeringatan);
            Controls.Add(b2);
            Controls.Add(b1);

            sibuk = true;
            DateTime h = DateTime.Today;
            dtDari.Value = new DateTime(h.Year, h.Month, 1);
            dtSampai.Value = h;
            sibuk = false;
            dtDari.ValueChanged += delegate { if (!sibuk) Muat(); };
            dtSampai.ValueChanged += delegate { if (!sibuk) Muat(); };
            cmbMesin.SelectedIndexChanged += delegate { if (!sibuk) Muat(); };
            txtCari.TextChanged += delegate { Tampil(); };
            chkNol.CheckedChanged += delegate { Tampil(); };
            chkLibur.CheckedChanged += delegate { if (sub.SelectedIndex == 3) { TampilHarian(); } };
            chkAbsen.CheckedChanged += delegate { if (sub.SelectedIndex == 3) { TampilHarian(); } };
            chkBelumTap.CheckedChanged += delegate { if (sub.SelectedIndex == 3) { TampilHarian(); } };
            cmbDept.SelectedIndexChanged += delegate { if (!isiFilter) { if (sub.SelectedIndex == 3) { TampilHarian(); } else { Tampil(); } } };
            cmbGrup.SelectedIndexChanged += delegate { if (!isiFilter) { if (sub.SelectedIndex == 3) { TampilHarian(); } else { Tampil(); } } };
            sub.SelectedIndexChanged += delegate { if (sub.SelectedIndex == 3) { if (harianKotor) { MuatHarian(); } else { TampilHarian(); } } else { Tampil(); } };
        }

        static Label Lbl(string t, int x, int y)
        {
            Label l = new Label();
            l.Text = t;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            return l;
        }

        static DateTimePicker Tgl(int x, int y)
        {
            DateTimePicker d = new DateTimePicker();
            d.Format = DateTimePickerFormat.Custom;
            d.CustomFormat = "dd-MM-yyyy";
            d.Location = new Point(x, y);
            d.Width = 110;
            return d;
        }

        static Button Tbl(string teks, int x, int w, EventHandler h)
        {
            Button b = Gaya.Tombol(teks, w, h);
            b.Location = new Point(x, 2);
            return b;
        }

        static void UrutAngka(DataGridView g, params int[] kolom)
        {
            g.SortCompare += delegate (object o, DataGridViewSortCompareEventArgs e)
            {
                if (Array.IndexOf(kolom, e.Column.Index) < 0) return;
                long a, b;
                if (long.TryParse(Convert.ToString(e.CellValue1), out a) && long.TryParse(Convert.ToString(e.CellValue2), out b))
                {
                    e.SortResult = a.CompareTo(b);
                    e.Handled = true;
                }
            };
        }

        void Rentang(int jenis)
        {
            DateTime h = DateTime.Today;
            DateTime dari, sampai;
            if (jenis == 0) { dari = new DateTime(h.Year, h.Month, 1); sampai = h; }
            else if (jenis == 1)
            {
                dari = new DateTime(h.Year, h.Month, 1).AddMonths(-1);
                sampai = dari.AddMonths(1).AddDays(-1);
            }
            else { dari = h.AddDays(-6); sampai = h; }
            sibuk = true;
            dtDari.Value = dari;
            dtSampai.Value = sampai;
            sibuk = false;
            Muat();
        }

        public void Muat()
        {
            if (sibuk) return;
            sibuk = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                if (!File.Exists(berkas)) { lblInfo.Text = "Database belum ada."; return; }
                DateTime dari = dtDari.Value.Date;
                DateTime sampai = dtSampai.Value.Date.AddDays(1);
                if (sampai <= dari) { lblInfo.Text = "Tanggal Sampai harus sama dengan atau setelah Dari."; return; }
                using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                {
                    orang = new Dictionary<string, Karyawan>(StringComparer.Ordinal);
                    foreach (Karyawan k in DaftarKaryawan.Muat(c)) { orang[k.Id] = k; }
                    List<StatusMesin> status = LaporanLog.Status(c, DateTime.Now);
                    IsiPilihanMesin(status);
                    string mesin = cmbMesin.SelectedIndex > 0 ? (string)cmbMesin.SelectedItem : null;
                    rincian = LaporanLog.Rincian(c, dari, sampai, mesin);
                    rekap = LaporanLog.Rekap(c, dari, sampai, mesin, orang);
                    gRincian.Columns[6].Visible = false;
                    MuatPolaOrang(c);
                    IsiFilterHarian();
                    stampMuat = StempelDb();
            harianKotor = true;
                    IsiStatus(status);
                    if (status.Count == 0)
                    {
                        lblPeringatan.Text = "Belum ada log di database. Gunakan Pull log atau Import CSV.";
                        lblPeringatan.ForeColor = Color.Firebrick;
                    }
                    else
                    {
                        List<string> belum = LaporanLog.MesinBelumLengkap(status, mesin, sampai, DateTime.Now);
                        if (belum.Count > 0)
                        {
                            lblPeringatan.Text = belum.Count + " mesin belum ditarik sampai akhir periode. Klik di sini untuk melihat Status mesin.";
                            lblPeringatan.ForeColor = Color.Firebrick;
                        }
                        else
                        {
                            lblPeringatan.Text = "Semua mesin yang dipilih punya log sampai akhir periode.";
                            lblPeringatan.ForeColor = Color.DarkGreen;
                        }
                    }
                }
                Tampil();
            }
            catch (Exception ex)
            {
                lblInfo.Text = "Gagal memuat log: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
                sibuk = false;
            }
        }

        void IsiPilihanMesin(List<StatusMesin> status)
        {
            string ingat = cmbMesin.SelectedIndex > 0 ? (string)cmbMesin.SelectedItem : null;
            cmbMesin.Items.Clear();
            cmbMesin.Items.Add("Semua mesin");
            foreach (StatusMesin s in status) { cmbMesin.Items.Add(s.Mesin); }
            int idx = ingat == null ? 0 : cmbMesin.Items.IndexOf(ingat);
            cmbMesin.SelectedIndex = idx < 0 ? 0 : idx;
        }

        static string NamaVerifikasi(string kode)
        {
            if (kode == "1") { return "Sidik jari"; }
            if (kode == "15") { return "Wajah"; }
            return kode;
        }

        static string Teks(long? v)
        {
            return v.HasValue ? v.Value.ToString(CultureInfo.InvariantCulture) : "-";
        }

        void IsiStatus(List<StatusMesin> status)
        {
            gStatus.Rows.Clear();
            foreach (StatusMesin s in status)
            {
                int n = gStatus.Rows.Add(s.Mesin, s.TapDiDb, s.TapTerbaru.Length > 0 ? s.TapTerbaru : "-",
                    s.TerakhirDitarik.Length > 0 ? s.TerakhirDitarik : "-", Teks(s.LogDiMesin), Teks(s.Kapasitas),
                    s.Persen >= 0 ? s.Persen + "%" : "-", Teks(s.SelisihJam), s.InfoDiambil.Length > 0 ? s.InfoDiambil : "-", s.TeksPeringatan);
                if (s.Peringatan.Count > 0) { gStatus.Rows[n].Cells[9].Style.BackColor = Gaya.Oranye; }
            }
            gStatus.ClearSelection();
        }

        static bool Ada(string teks, string cari)
        {
            return teks.IndexOf(cari, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        bool CocokOrang(string id, string q)
        {
            if (q.Length == 0 || Ada(id, q)) return true;
            Karyawan k;
            if (orang.TryGetValue(id, out k)) { return Ada(k.Nama, q) || Ada(k.Departemen, q); }
            return false;
        }

        void Tampil()
        {
            string q = txtCari.Text.Trim();
            rincianTampil = new List<RincianTap>();
            foreach (RincianTap t in rincian) { if (LolosFilterHarian(t.Id) && CocokOrang(t.Id, q)) rincianTampil.Add(t); }
            rekapTampil = new List<RekapOrang>();
            foreach (RekapOrang x in rekap)
            {
                if (chkNol.Checked && x.Tap != 0) continue;
                if (!LolosFilterHarian(x.Id)) continue;
                if (q.Length > 0 && !Ada(x.Id, q) && !Ada(x.Nama, q) && !Ada(x.Departemen, q)) continue;
                rekapTampil.Add(x);
            }

            gRincian.SuspendLayout();
            gRincian.Rows.Clear();
            List<DataGridViewRow> baris = new List<DataGridViewRow>();
            int n = 0;
            foreach (RincianTap t in rincianTampil)
            {
                if (n++ >= BatasRincian) break;
                Karyawan k;
                string nama = "", dept = "";
                if (orang.TryGetValue(t.Id, out k)) { nama = k.Nama; dept = k.Departemen; }
                DataGridViewRow r = new DataGridViewRow();
                r.CreateCells(gRincian, t.Id, nama, dept, t.Waktu, t.Mesin, NamaVerifikasi(Convert.ToString(t.Verifikasi)), t.Status, t.WorkCode);
                baris.Add(r);
            }
            gRincian.Rows.AddRange(baris.ToArray());
            gRincian.ResumeLayout();
            gRincian.ClearSelection();

            gRekap.SuspendLayout();
            gRekap.Rows.Clear();
            List<DataGridViewRow> baris2 = new List<DataGridViewRow>();
            foreach (RekapOrang x in rekapTampil)
            {
                DataGridViewRow r = new DataGridViewRow();
                r.CreateCells(gRekap, x.Id, x.Nama, x.Departemen, x.Tap, x.Hari, x.Terakhir, x.Catatan);
                if (x.Catatan.Length > 0) r.Cells[6].Style.BackColor = Gaya.Oranye;
                baris2.Add(r);
            }
            gRekap.Rows.AddRange(baris2.ToArray());
            gRekap.ResumeLayout();
            gRekap.ClearSelection();

            int hadir = 0, nol = 0;
            foreach (RekapOrang x in rekap) { if (x.Tap > 0) hadir++; else nol++; }
            lblInfo.Text = "Periode " + dtDari.Value.ToString("dd-MM-yyyy") + " s/d " + dtSampai.Value.ToString("dd-MM-yyyy")
                + ": " + rincian.Count + " tap, " + hadir + " ID hadir, " + nol + " ID tidak pernah tap.   Rincian menampilkan "
                + gRincian.Rows.Count + " dari " + rincianTampil.Count + (rincianTampil.Count > BatasRincian ? " (dibatasi, ekspor memuat semua)" : "") + ".";
            if (sub.SelectedIndex == 3) { if (harianKotor) { MuatHarian(); } else { TampilHarian(); } }
        }

        // ---- Tab Harian (tahap F bagian 3): jadwal shift salinan HRIS + log absensi lokal ----
        void MuatHarian()
        {
            harianKotor = false;
            harian = new List<BarisHarian>();
            jadwalAda = 0;
            Cursor = Cursors.WaitCursor;
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                if (File.Exists(berkas))
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                    {
                        DateTime dari = dtDari.Value.Date;
                        DateTime sampai = dtSampai.Value.Date;
                        jadwalAda = LaporanHarian.JumlahJadwal(c, dari, sampai);
                        harian = LaporanHarian.Muat(c, dari, sampai, DateTime.Now, cmbMesin.SelectedIndex > 0 ? (string)cmbMesin.SelectedItem : null);
                        MuatPolaOrang(c);
                        IsiFilterHarian();
                    }
                }
            }
            catch (Exception ex)
            {
                lblInfo.Text = "Gagal memuat laporan harian: " + ex.Message;
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            TampilHarian();
        }

        string TeksFilterHarian()
        {
            string s = "";
            if (cmbDept.SelectedIndex > 0) { s += "[Department: " + cmbDept.SelectedItem + "] "; }
            if (cmbGrup.SelectedIndex > 0) { s += "[Grup: " + cmbGrup.SelectedItem + "] "; }
            return s;
        }

        void MuatPolaOrang(SQLiteConnection c)
        {
            polaOrang = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, pola FROM jadwal_karyawan", c))
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) { polaOrang[Convert.ToString(r[0])] = Convert.ToString(r[1]); }
                }
            }
            catch (SQLiteException) { }
        }

        static void IsiCombo(ComboBox cmb, string semua, IEnumerable<string> isi, string kosong, string pilih)
        {
            cmb.BeginUpdate();
            cmb.Items.Clear();
            cmb.Items.Add(semua);
            foreach (string s in isi) { cmb.Items.Add(s); }
            if (kosong != null) { cmb.Items.Add(kosong); }
            int i = pilih.Length > 0 ? cmb.Items.IndexOf(pilih) : 0;
            cmb.SelectedIndex = i < 0 ? 0 : i;
            cmb.EndUpdate();
        }

        void IsiFilterHarian()
        {
            string pilihD = cmbDept.SelectedIndex > 0 ? (string)cmbDept.SelectedItem : "";
            string pilihG = cmbGrup.SelectedIndex > 0 ? (string)cmbGrup.SelectedItem : "";
            SortedDictionary<string, bool> dept = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            SortedDictionary<string, bool> grup = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            bool kosongDept = false;
            bool kosongGrup = false;
            HashSet<string> sudah = new HashSet<string>(StringComparer.Ordinal);
            foreach (string idOrang in orang.Keys)
            {
                if (!sudah.Add(idOrang)) { continue; }
                Karyawan k;
                string d = orang.TryGetValue(idOrang, out k) ? k.Departemen : "";
                if (string.IsNullOrEmpty(d)) { kosongDept = true; } else { dept[d] = true; }
                string p;
                if (polaOrang.TryGetValue(idOrang, out p) && p.Length > 0) { grup[p] = true; } else { kosongGrup = true; }
            }
            isiFilter = true;
            try
            {
                IsiCombo(cmbDept, SemuaDept, dept.Keys, kosongDept ? TanpaDept : null, pilihD);
                IsiCombo(cmbGrup, SemuaGrup, grup.Keys, kosongGrup ? TanpaGrup : null, pilihG);
            }
            finally { isiFilter = false; }
        }

        bool LolosFilterHarian(string id)
        {
            if (cmbDept.SelectedIndex > 0)
            {
                Karyawan k;
                string d = orang.TryGetValue(id, out k) ? k.Departemen : "";
                if (d == null) { d = ""; }
                string pilih = (string)cmbDept.SelectedItem;
                bool cocok = pilih == TanpaDept ? d.Length == 0 : string.Equals(d, pilih, StringComparison.Ordinal);
                if (!cocok) { return false; }
            }
            if (cmbGrup.SelectedIndex > 0)
            {
                string p;
                bool ada = polaOrang.TryGetValue(id, out p);
                string pilih = (string)cmbGrup.SelectedItem;
                bool cocok = pilih == TanpaGrup ? !ada : (ada && string.Equals(p, pilih, StringComparison.Ordinal));
                if (!cocok) { return false; }
            }
            return true;
        }

        
static string JamHarian(bool ada, DateTime w, DateTime tanggal)
        {
            if (!ada) { return "-"; }
            string s = w.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (w.Date > tanggal.Date) { s += " (+1)"; }
            return s;
        }

        static string DurasiHarian(HasilHari h)
        {
            if (!h.AdaMasuk || !h.AdaPulang) { return "-"; }
            TimeSpan d = h.Pulang - h.Masuk;
            return ((int)d.TotalHours).ToString(CultureInfo.InvariantCulture) + ":" + d.Minutes.ToString("00", CultureInfo.InvariantCulture);
        }

        static Color WarnaHarian(string status)
        {
            if (status == "Tidak Lengkap") { return Gaya.Oranye; }
            if (status == "Tidak Hadir") { return Color.FromArgb(255, 205, 205); }
            if (status == "Belum selesai") { return Color.FromArgb(255, 245, 190); }
            return Color.Empty;
        }

        void TampilHarian()
        {
            string q = txtCari.Text.Trim();
            harianTampil = new List<BarisHarian>();
            int hadir = 0, lengkap = 0, absen = 0, belum = 0, libur = 0;
            foreach (BarisHarian b in harian)
            {
                string st = b.Hasil.Status;
                if (!LolosFilterHarian(b.Id)) continue;
                if (st == "Hadir") hadir++;
                else if (st == "Tidak Lengkap") lengkap++;
                else if (st == "Tidak Hadir") absen++;
                else if (st == "Belum selesai") belum++;
                else if (st == "Libur") libur++;
                if (chkLibur.Checked && st == "Libur" && b.Hasil.Catatan.Length == 0) continue;
                if (chkAbsen.Checked && st == "Tidak Hadir") continue;
                if (chkBelumTap.Checked && st == "Belum selesai" && !b.Hasil.AdaMasuk && !b.Hasil.AdaPulang) continue;
                if (!CocokOrang(b.Id, q)) continue;
                harianTampil.Add(b);
            }
            UrutkanHarian();
            gHarian.RowCount = 0;
            gHarian.RowCount = harianTampil.Count;
            gHarian.Invalidate();
            gHarian.ClearSelection();

            if (jadwalAda == 0)
            {
                lblInfo.Text = "Belum ada jadwal shift pada rentang ini. Gunakan tombol Pull shift di atas untuk rentang tanggal ini.";
            }
            else
            {
                lblInfo.Text = TeksFilterHarian() + "Harian " + dtDari.Value.ToString("dd-MM-yyyy") + " s/d " + dtSampai.Value.ToString("dd-MM-yyyy")
                    + ": Hadir " + hadir + ", Tidak Lengkap " + lengkap + ", Tidak Hadir " + absen + ", Belum selesai " + belum + ", Libur " + libur
                    + ".   Tampil " + harianTampil.Count + " baris (semua). Klik judul kolom untuk mengurutkan. Tidak Hadir bisa palsu bila log mesin belum ditarik."
                    + (cmbMesin.SelectedIndex > 0 ? " Mesin " + cmbMesin.SelectedItem + ": hanya tap dari mesin ini yang dihitung." : "");
            }
        }

        object NilaiHarian(int baris, int kol)
        {
            if (baris < 0 || baris >= harianTampil.Count) { return ""; }
            BarisHarian b = harianTampil[baris];
            HasilHari h = b.Hasil;
            Karyawan k;
            switch (kol)
            {
                case 0: return b.Tanggal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                case 1: return b.Id;
                case 2: return orang.TryGetValue(b.Id, out k) ? k.Nama : "";
                case 3: return orang.TryGetValue(b.Id, out k) ? k.Departemen : "";
                case 4: return h.Shift.Length > 0 ? h.Shift : "-";
                case 5: return JamHarian(h.AdaMasuk, h.Masuk, b.Tanggal);
                case 6: return JamHarian(h.AdaPulang, h.Pulang, b.Tanggal);
                case 7: return b.MesinMasuk.Length > 0 ? b.MesinMasuk : "-";
                case 8: return b.MesinPulang.Length > 0 ? b.MesinPulang : "-";
                case 9: return DurasiHarian(h);
                case 10: return h.Telat;
                case 11: return h.PulangCepat;
                case 12: return h.Status;
                case 13: return CatatanHarian(h);
            }
            return "";
        }

        void WarnaSelHarian(DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= harianTampil.Count) { return; }
            HasilHari h = harianTampil[e.RowIndex].Hasil;
            Color w = Color.Empty;
            if (e.ColumnIndex == 12) { w = WarnaHarian(h.Status); }
            else if (e.ColumnIndex == 10 && h.Telat > 0) { w = Color.FromArgb(255, 235, 170); }
            else if (e.ColumnIndex == 11 && h.PulangCepat > 0) { w = Color.FromArgb(255, 235, 170); }
            if (w != Color.Empty) { e.CellStyle.BackColor = w; }
        }

        void UrutHarian(int kol)
        {
            if (hSortKol == kol) { hSortNaik = !hSortNaik; }
            else { hSortKol = kol; hSortNaik = true; }
            TampilHarian();
        }

        static int BandingTeks(string a, string b)
        {
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static double MenitJam(bool ada, DateTime w)
        {
            return ada ? w.TimeOfDay.TotalMinutes : -1;
        }

        static double MenitDurasi(HasilHari h)
        {
            return (h.AdaMasuk && h.AdaPulang) ? (h.Pulang - h.Masuk).TotalMinutes : -1;
        }

        int BandingHarian(BarisHarian a, BarisHarian b, int kol)
        {
            HasilHari x = a.Hasil;
            HasilHari y = b.Hasil;
            Karyawan ka = null;
            Karyawan kb = null;
            switch (kol)
            {
                case 0: return a.Tanggal.CompareTo(b.Tanggal);
                case 1:
                    long la, lb;
                    if (long.TryParse(a.Id, out la) && long.TryParse(b.Id, out lb)) { return la.CompareTo(lb); }
                    return BandingTeks(a.Id, b.Id);
                case 2:
                    orang.TryGetValue(a.Id, out ka);
                    orang.TryGetValue(b.Id, out kb);
                    return BandingTeks(ka == null ? "" : ka.Nama, kb == null ? "" : kb.Nama);
                case 3:
                    orang.TryGetValue(a.Id, out ka);
                    orang.TryGetValue(b.Id, out kb);
                    return BandingTeks(ka == null ? "" : ka.Departemen, kb == null ? "" : kb.Departemen);
                case 4: return BandingTeks(x.Shift, y.Shift);
                case 5: return MenitJam(x.AdaMasuk, x.Masuk).CompareTo(MenitJam(y.AdaMasuk, y.Masuk));
                case 6: return MenitJam(x.AdaPulang, x.Pulang).CompareTo(MenitJam(y.AdaPulang, y.Pulang));
                case 7: return BandingTeks(a.MesinMasuk, b.MesinMasuk);
                case 8: return BandingTeks(a.MesinPulang, b.MesinPulang);
                case 9: return MenitDurasi(x).CompareTo(MenitDurasi(y));
                case 10: return x.Telat.CompareTo(y.Telat);
                case 11: return x.PulangCepat.CompareTo(y.PulangCepat);
                case 12: return BandingTeks(x.Status, y.Status);
                case 13: return BandingTeks(CatatanHarian(x), CatatanHarian(y));
            }
            return 0;
        }

        void UrutkanHarian()
        {
            if (hSortKol < 0) { return; }
            int kol = hSortKol;
            bool naik = hSortNaik;
            harianTampil.Sort(delegate (BarisHarian a, BarisHarian b)
            {
                int r = BandingHarian(a, b, kol);
                if (r == 0) { r = a.Tanggal.CompareTo(b.Tanggal); }
                if (r == 0) { r = BandingTeks(a.Id, b.Id); }
                return naik ? r : -r;
            });
            foreach (DataGridViewColumn c in gHarian.Columns) { c.HeaderCell.SortGlyphDirection = SortOrder.None; }
            gHarian.Columns[kol].HeaderCell.SortGlyphDirection = naik ? SortOrder.Ascending : SortOrder.Descending;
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

        static string CatatanHarian(HasilHari h)
        {
            List<string> a = new List<string>();
            if (h.Telat > 0) { a.Add("Telat " + h.Telat + " menit"); }
            if (h.PulangCepat > 0) { a.Add("Pulang cepat " + h.PulangCepat + " menit"); }
            if (h.Catatan.Length > 0) { a.Add(h.Catatan); }
            return string.Join("; ", a.ToArray());
        }

        string CsvHarian()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Tanggal;ID;Nama;Departemen;Shift;Masuk;Pulang;Mesin masuk;Mesin pulang;Durasi;Telat (menit);Pulang cepat (menit);Status;Catatan\r\n");
            foreach (BarisHarian b in harianTampil)
            {
                Karyawan k;
                string nama = "", dept = "";
                if (orang.TryGetValue(b.Id, out k)) { nama = k.Nama; dept = k.Departemen; }
                HasilHari h = b.Hasil;
                sb.Append(b.Tanggal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(';')
                  .Append(Sel(b.Id)).Append(';').Append(Sel(nama)).Append(';').Append(Sel(dept)).Append(';')
                  .Append(Sel(h.Shift)).Append(';')
                  .Append(h.AdaMasuk ? h.Masuk.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "").Append(';')
                  .Append(h.AdaPulang ? h.Pulang.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "").Append(';')
                  .Append(Sel(b.MesinMasuk)).Append(';').Append(Sel(b.MesinPulang)).Append(';')
                  .Append(DurasiHarian(h) == "-" ? "" : DurasiHarian(h)).Append(';')
                  .Append(h.Telat).Append(';').Append(h.PulangCepat).Append(';')
                  .Append(Sel(h.Status)).Append(';').Append(Sel(CatatanHarian(h))).Append("\r\n");
            }
            return sb.ToString();
        }

        void EksporHarian()
        {
            if (harianKotor) { MuatHarian(); }
            int jml = harianTampil.Count;
            if (jml == 0) { MessageBox.Show("Tidak ada baris harian untuk diekspor.", "Export CSV"); return; }
            if (MessageBox.Show("Berkas CSV berisi data pribadi karyawan. Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Export CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Ekspor laporan harian";
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = "harian_" + dtDari.Value.ToString("yyyyMMdd") + "_" + dtSampai.Value.ToString("yyyyMMdd") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, CsvHarian(), new UTF8Encoding(true));
                    AuditLog.Tulis("Ekspor log", "harian " + jml + " baris");
                    MessageBox.Show("Selesai:\r\n" + dlg.FileName, "Export CSV");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menyimpan: " + ex.Message, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Stempel database: berubah bila berkas database (atau -wal) ditulis. Dipakai agar pindah tab tidak memuat ulang bila data sama.
        public static string StempelDb()
        {
            try
            {
                string b = HdtDatabase.BerkasDefault();
                StringBuilder sb = new StringBuilder();
                foreach (string f in new string[] { b, b + "-wal" })
                {
                    FileInfo fi = new FileInfo(f);
                    sb.Append(fi.Exists ? fi.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture) + ":" + fi.Length.ToString(CultureInfo.InvariantCulture) : "-").Append('|');
                }
                return sb.ToString();
            }
            catch (Exception)
            {
                return "";
            }
        }

        // Dipanggil saat pindah ke tab Log absensi: memuat ulang hanya bila database berubah sejak muat terakhir.
        public void MuatBilaBerubah()
        {
            string s = StempelDb();
            if (s.Length > 0 && s == stampMuat) { return; }
            Muat();
        }

        static string Sel(string s)
        {
            if (s == null) { s = ""; }
            if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) { s = "'" + s; }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        string CsvRincian()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("ID;Nama;Departemen;Waktu;Mesin;Verifikasi;Status;Workcode\r\n");
            foreach (RincianTap t in rincianTampil)
            {
                Karyawan k;
                string nama = "", dept = "";
                if (orang.TryGetValue(t.Id, out k)) { nama = k.Nama; dept = k.Departemen; }
                sb.Append(Sel(t.Id)).Append(';').Append(Sel(nama)).Append(';').Append(Sel(dept)).Append(';')
                  .Append(t.Waktu).Append(';').Append(Sel(t.Mesin)).Append(';').Append(t.Verifikasi).Append(';')
                  .Append(t.Status).Append(';').Append(t.WorkCode).Append("\r\n");
            }
            return sb.ToString();
        }

        string CsvRekap()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("ID;Nama;Departemen;Jumlah tap;Hari hadir;Tap terakhir;Catatan\r\n");
            foreach (RekapOrang x in rekapTampil)
            {
                sb.Append(Sel(x.Id)).Append(';').Append(Sel(x.Nama)).Append(';').Append(Sel(x.Departemen)).Append(';')
                  .Append(x.Tap).Append(';').Append(x.Hari).Append(';').Append(x.Terakhir).Append(';').Append(Sel(x.Catatan)).Append("\r\n");
            }
            return sb.ToString();
        }

        void Ekspor()
        {
            if (sub.SelectedIndex == 3) { EksporHarian(); return; }
            if (sub.SelectedIndex > 1) { MessageBox.Show("Ekspor tersedia untuk tab Rincian, Rekap, dan Harian.", "Export CSV"); return; }
            bool rek = sub.SelectedIndex == 1;
            int jml = rek ? rekapTampil.Count : rincianTampil.Count;
            if (jml == 0) { MessageBox.Show("Tidak ada baris untuk diekspor.", "Export CSV"); return; }
            if (MessageBox.Show("Berkas CSV berisi data pribadi karyawan. Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Export CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Ekspor " + (rek ? "rekap" : "rincian") + " log";
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = (rek ? "rekap_log_" : "rincian_log_") + dtDari.Value.ToString("yyyyMMdd") + "_" + dtSampai.Value.ToString("yyyyMMdd") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, rek ? CsvRekap() : CsvRincian(), new UTF8Encoding(true));
                    AuditLog.Tulis("Ekspor log", (rek ? "rekap " : "rincian ") + jml + " baris");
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