using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Daftar pilihan untuk dialog aturan. Hanya membaca database lokal.
    public static class PenempatanPilihan
    {
        static List<string> Baca(SQLiteConnection c, string sql)
        {
            List<string> l = new List<string>();
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string s = Convert.ToString(r.GetValue(0));
                    if (!string.IsNullOrEmpty(s)) { l.Add(s); }
                }
            }
            return l;
        }

        public static List<string> Department(SQLiteConnection c)
        {
            return Baca(c, "SELECT nama FROM department_hris ORDER BY nama");
        }

        public static List<string> Mesin(SQLiteConnection c)
        {
            return Baca(c, "SELECT nama FROM mesin ORDER BY nama");
        }
    }

    // Dialog tambah aturan penempatan.
    public class PenempatanDialog : Form
    {
        ComboBox cmbTipe;
        ComboBox cmbNilai;
        ComboBox cmbMesin;
        CheckBox chkSub;
        Label lblBantu;
        List<string> daftarDept;

        public string Tipe = "";
        public string Nilai = "";
        public string Mesin = "";
        public bool SubIkut = true;

        public PenempatanDialog(List<string> departments, List<string> mesinList)
        {
            daftarDept = departments;
            Text = "Tambah ke Daftar";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(500, 270);

            Label l1 = new Label();
            l1.Text = "Tipe";
            l1.AutoSize = true;
            l1.Location = new Point(12, 18);
            cmbTipe = new ComboBox();
            cmbTipe.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTipe.Items.AddRange(new object[] { "department", "orang", "kecuali" });
            cmbTipe.Location = new Point(110, 14);
            cmbTipe.Width = 200;

            Label l2 = new Label();
            l2.Text = "Department / ID";
            l2.AutoSize = true;
            l2.Location = new Point(12, 52);
            cmbNilai = new ComboBox();
            cmbNilai.DropDownStyle = ComboBoxStyle.DropDown;
            cmbNilai.Location = new Point(110, 48);
            cmbNilai.Width = 370;

            Label l3 = new Label();
            l3.Text = "Mesin";
            l3.AutoSize = true;
            l3.Location = new Point(12, 86);
            cmbMesin = new ComboBox();
            cmbMesin.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMesin.Items.Add("* (semua mesin)");
            foreach (string m in mesinList) { cmbMesin.Items.Add(m); }
            cmbMesin.SelectedIndex = 0;
            cmbMesin.Location = new Point(110, 82);
            cmbMesin.Width = 200;

            chkSub = new CheckBox();
            chkSub.Text = "Sub-department ikut";
            chkSub.Checked = true;
            chkSub.AutoSize = true;
            chkSub.Location = new Point(110, 116);

            lblBantu = new Label();
            lblBantu.AutoSize = false;
            lblBantu.Location = new Point(12, 148);
            lblBantu.Size = new Size(470, 70);

            Button ok = new Button();
            ok.Text = "Simpan";
            ok.Size = new Size(100, 30);
            ok.Location = new Point(280, 228);
            ok.Click += delegate { Simpan(); };
            Button batal = new Button();
            batal.Text = "Batal";
            batal.Size = new Size(100, 30);
            batal.Location = new Point(390, 228);
            batal.DialogResult = DialogResult.Cancel;

            Controls.Add(l1);
            Controls.Add(cmbTipe);
            Controls.Add(l2);
            Controls.Add(cmbNilai);
            Controls.Add(l3);
            Controls.Add(cmbMesin);
            Controls.Add(chkSub);
            Controls.Add(lblBantu);
            Controls.Add(ok);
            Controls.Add(batal);
            AcceptButton = ok;
            CancelButton = batal;

            cmbTipe.SelectedIndexChanged += delegate { Segarkan(); };
            cmbTipe.SelectedIndex = 0;
        }

        void Segarkan()
        {
            cmbNilai.Items.Clear();
            cmbNilai.Text = "";
            string tipe = Convert.ToString(cmbTipe.SelectedItem);
            if (tipe == "department")
            {
                foreach (string d in daftarDept) { cmbNilai.Items.Add(d); }
                chkSub.Enabled = true;
                lblBantu.Text = "Semua ID di department ini masuk ke mesin yang dipilih. Pilih dari daftar atau ketik nama persis.";
            }
            else if (tipe == "orang")
            {
                chkSub.Enabled = false;
                lblBantu.Text = "Ketik ID satu orang, atau * untuk semua orang. Mesin * berarti semua mesin.";
            }
            else
            {
                chkSub.Enabled = false;
                lblBantu.Text = "Mengeluarkan satu ID dari mesin yang dipilih, walaupun aturan lain memasukkannya. Ketik ID.";
            }
        }

        void Simpan()
        {
            string nilai = (cmbNilai.Text ?? "").Trim();
            if (nilai.Length == 0)
            {
                MessageBox.Show("Department atau ID belum diisi.", "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Tipe = Convert.ToString(cmbTipe.SelectedItem);
            Nilai = nilai;
            Mesin = cmbMesin.SelectedIndex <= 0 ? "*" : Convert.ToString(cmbMesin.SelectedItem);
            SubIkut = chkSub.Enabled && chkSub.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    // Layar Penempatan: mengatur aturan siapa masuk mesin mana, dan melihat hasil hitungannya.
    // Hanya menyentuh database lokal. Tidak menulis apa pun ke mesin.
    public class PenempatanForm : Form
    {
        DataGridView gAturan;
        DataGridView gHasil;
        TextBox txtCari;
        ComboBox cmbLihat;
        HashSet<string> tercentang = new HashSet<string>();
        bool mengisi;
        RencanaPanel rencana;
        Dictionary<string, string> namaId = new Dictionary<string, string>();
        Label lblCentang;
        TextBox txtRingkas;
        List<PenempatanAturan> aturan = new List<PenempatanAturan>();
        PenempatanHasil hasil = new PenempatanHasil();
        PenempatanDiagnosa diag = new PenempatanDiagnosa();

        static string Pengguna()
        {
            return Environment.UserName + "@" + Environment.MachineName;
        }

        static DataGridView BuatGrid(string[] kolom)
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.BackgroundColor = Color.White;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            for (int i = 0; i < kolom.Length; i++) { g.Columns.Add("k" + i, kolom[i]); }
            return g;
        }

        public void Tanam(Control induk)
        {
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            MinimumSize = new Size(0, 0);
            Dock = DockStyle.Fill;
            BackColor = induk.BackColor;
            induk.Controls.Add(this);
            Show();
        }

        public void MuatUlang()
        {
            Muat();
        }

        public PenempatanForm()
        {
            Text = "Distribusi karyawan";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1100, 620);
            MinimumSize = new Size(900, 420);
            Padding = new Padding(8);

            FlowLayoutPanel atas = new FlowLayoutPanel();
            atas.Dock = DockStyle.Top;
            atas.Height = 42;
            atas.WrapContents = false;
            atas.Controls.Add(Gaya.Tombol("Tambah ke Daftar...", 170, delegate { Tambah(); }));
            atas.Controls.Add(Gaya.Tombol("Hapus", 80, delegate { HapusAtauMassal(); }));
            atas.Controls.Add(Gaya.Tombol("Aktif / nonaktif", 120, delegate { AlihkanAtauMassal(); }));
            atas.Controls.Add(Gaya.Tombol("Ganti Kirim/Hapus", 150, delegate { GantiTindakan(); }));
            atas.Controls.Add(Gaya.Tombol("Muat ulang", 100, delegate { Muat(); }));
            Label cat = new Label();
            cat.Text = "Daftar disimpan di database lokal. Kirim ke mesin lewat sub-tab Rencana Kirim.";
            cat.AutoSize = true;
            cat.Margin = new Padding(16, 9, 0, 0);
            atas.Controls.Add(cat);

            TabControl tab = new TabControl();
            tab.Dock = DockStyle.Fill;
            TabPage pAturan = new TabPage("Daftar");
            TabPage pHasil = new TabPage("Cek per Orang");
            TabPage pRingkas = new TabPage("Ringkasan");

            gAturan = BuatGrid(new string[] { "No.", "Tipe", "Target", "Nama", "Mesin", "Sub-dept", "Status", "Dibuat", "Oleh", "Tindakan" });
            gAturan.ReadOnly = false;
            gAturan.MultiSelect = true;
            foreach (DataGridViewColumn kolA in gAturan.Columns) { kolA.ReadOnly = true; }
            DataGridViewCheckBoxColumn kCentangA = new DataGridViewCheckBoxColumn();
            kCentangA.Name = "kCentangA";
            kCentangA.HeaderText = "Pilih";
            kCentangA.Width = 50;
            kCentangA.ReadOnly = false;
            kCentangA.SortMode = DataGridViewColumnSortMode.NotSortable;
            gAturan.Columns.Insert(0, kCentangA);
            gAturan.Columns["k9"].DisplayIndex = 3;
            gAturan.CurrentCellDirtyStateChanged += delegate { if (gAturan.IsCurrentCellDirty) { gAturan.CommitEdit(DataGridViewDataErrorContexts.Commit); } };
            pAturan.Controls.Add(gAturan);

            gHasil = BuatGrid(new string[] { "ID Finger", "Nama", "Department", "Jumlah mesin", "Mesin" });
            gHasil.ReadOnly = false;
            gHasil.MultiSelect = true;
            foreach (DataGridViewColumn kol in gHasil.Columns) { kol.ReadOnly = true; }
            DataGridViewCheckBoxColumn kCentang = new DataGridViewCheckBoxColumn();
            kCentang.Name = "kCentang";
            kCentang.HeaderText = "Pilih";
            kCentang.Width = 50;
            kCentang.ReadOnly = false;
            kCentang.SortMode = DataGridViewColumnSortMode.NotSortable;
            gHasil.Columns.Insert(0, kCentang);
            kCentang.SortMode = DataGridViewColumnSortMode.Automatic;
            NomorBaris.Pasang(gHasil);
            gHasil.CurrentCellDirtyStateChanged += delegate { if (gHasil.IsCurrentCellDirty) { gHasil.CommitEdit(DataGridViewDataErrorContexts.Commit); } };
            gHasil.CellValueChanged += GantiCentang;
            Panel barCari = new Panel();
            barCari.Dock = DockStyle.Top;
            barCari.Height = 34;
            Label lc = new Label();
            lc.Text = "Cari";
            lc.AutoSize = true;
            lc.Location = new Point(4, 9);
            txtCari = new TextBox();
            txtCari.Location = new Point(40, 6);
            txtCari.Width = 130;
            txtCari.TextChanged += delegate { IsiHasil(); };
            cmbLihat = new ComboBox();
            cmbLihat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLihat.Items.AddRange(new object[] { "Daftar Kirim", "Daftar Hapus" });
            cmbLihat.SelectedIndex = 0;
            cmbLihat.Location = new Point(180, 6);
            cmbLihat.Width = 125;
            cmbLihat.SelectedIndexChanged += delegate { tercentang.Clear(); IsiHasil(); UbahLabelCentang(); };
            barCari.Controls.Add(cmbLihat);
            barCari.Controls.Add(lc);
            barCari.Controls.Add(txtCari);
            Control bSemua = Gaya.Tombol("Centang semua yang tampil", 190, delegate { CentangSemuaTampil(true); });
            bSemua.Location = new Point(316, 2);
            barCari.Controls.Add(bSemua);
            Control bBersih = Gaya.Tombol("Hapus centang", 110, delegate { HapusSemuaCentang(); });
            bBersih.Location = new Point(512, 2);
            barCari.Controls.Add(bBersih);
            Control bKecuali = Gaya.Tombol("Kecualikan yang dicentang...", 220, delegate { KecualikanDicentang(); });
            bKecuali.Location = new Point(628, 2);
            barCari.Controls.Add(bKecuali);
            lblCentang = new Label();
            lblCentang.Text = "Dicentang: 0";
            lblCentang.AutoSize = true;
            lblCentang.Location = new Point(856, 9);
            barCari.Controls.Add(lblCentang);
            pHasil.Controls.Add(gHasil);
            pHasil.Controls.Add(barCari);

            txtRingkas = new TextBox();
            txtRingkas.Multiline = true;
            txtRingkas.ReadOnly = true;
            txtRingkas.ScrollBars = ScrollBars.Vertical;
            txtRingkas.Dock = DockStyle.Fill;
            txtRingkas.Font = new Font("Consolas", 10f);
            pRingkas.Controls.Add(txtRingkas);

            tab.TabPages.Add(pAturan);
            tab.TabPages.Add(pHasil);
            tab.TabPages.Add(pRingkas);
            TabPage pRencana = new TabPage("Rencana Kirim");
            rencana = new RencanaPanel();
            rencana.Dock = DockStyle.Fill;
            pRencana.Controls.Add(rencana);
            tab.TabPages.Add(pRencana);

            Controls.Add(tab);
            Controls.Add(atas);
            Shown += delegate { Muat(); };
        }

        void Muat()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                if (!File.Exists(berkas))
                {
                    aturan = new List<PenempatanAturan>();
                    hasil = new PenempatanHasil();
                    diag = new PenempatanDiagnosa();
                }
                else
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                    {
                        aturan = PenempatanDb.Daftar(c);
                        hasil = PenempatanDb.Hitung(c);
                        diag = PenempatanDb.Diagnosa(c);
                        namaId = PenempatanDb.NamaSemuaId(c);
                    }
                }
                if (cmbLihat != null && hasil.PerId.Count == 0 && hasil.PerIdHapus.Count > 0) { cmbLihat.SelectedIndex = 1; }
                IsiAturan();
                IsiHasil();
                IsiRingkas();
                if (rencana != null) { rencana.Muat(); }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat: " + ex.Message, "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        void IsiAturan()
        {
            gAturan.Rows.Clear();
            foreach (PenempatanAturan a in aturan)
            {
                string sub = a.Tipe == PenempatanDb.TipeDepartment ? (a.SubIkut ? "ya" : "tidak") : "";
                gAturan.Rows.Add(false, a.Id, a.Tipe, a.Nilai, NamaAturan(a), a.Mesin == PenempatanDb.Semua ? "* (semua)" : a.Mesin, sub, a.Aktif ? "aktif" : "nonaktif", a.Dibuat, a.Oleh, a.Tindakan == PenempatanDb.TindakanHapus ? "Hapus" : "Kirim");
                if (a.Tindakan == PenempatanDb.TindakanHapus) { gAturan.Rows[gAturan.Rows.Count - 1].DefaultCellStyle.BackColor = Color.FromArgb(255, 225, 225); }
            }
        }

        static int BandingId(string a, string b)
        {
            long x;
            long y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) { return x.CompareTo(y); }
            return string.CompareOrdinal(a, b);
        }

        bool LihatHapus()
        {
            return cmbLihat != null && cmbLihat.SelectedIndex == 1;
        }

        Dictionary<string, List<string>> Peta()
        {
            return LihatHapus() ? hasil.PerIdHapus : hasil.PerId;
        }

        void IsiHasil()
        {
            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();
            List<string> ids = new List<string>(Peta().Keys);
            ids.Sort(BandingId);
            gHasil.Rows.Clear();
            foreach (string id in ids)
            {
                string nama;
                string dept;
                hasil.NamaId.TryGetValue(id, out nama);
                hasil.DeptId.TryGetValue(id, out dept);
                string mesin = string.Join(", ", Peta()[id].ToArray());
                if (kata.Length > 0 && (id + " " + nama + " " + dept + " " + mesin).ToLowerInvariant().IndexOf(kata) < 0) { continue; }
                gHasil.Rows.Add(tercentang.Contains(id), id, nama, dept, Peta()[id].Count, mesin);
            }
        }

        void GantiCentang(object pengirim, DataGridViewCellEventArgs e)
        {
            if (mengisi || e.RowIndex < 0 || e.ColumnIndex != 0) { return; }
            DataGridViewRow r = gHasil.Rows[e.RowIndex];
            string id = Convert.ToString(r.Cells[1].Value);
            if (SudahCentang(r)) { tercentang.Add(id); } else { tercentang.Remove(id); }
            UbahLabelCentang();
        }

        static bool SudahCentang(DataGridViewRow r)
        {
            object v = r.Cells[0].Value;
            return v is bool && (bool)v;
        }

        void UbahLabelCentang()
        {
            if (lblCentang != null) { lblCentang.Text = "Dicentang: " + tercentang.Count; }
        }

        void AturCentang(DataGridViewRow r, bool nilai)
        {
            string id = Convert.ToString(r.Cells[1].Value);
            mengisi = true;
            try { r.Cells[0].Value = nilai; }
            finally { mengisi = false; }
            if (nilai) { tercentang.Add(id); } else { tercentang.Remove(id); }
        }

        void CentangSemuaTampil(bool nilai)
        {
            foreach (DataGridViewRow r in gHasil.Rows) { AturCentang(r, nilai); }
            UbahLabelCentang();
        }

        void HapusSemuaCentang()
        {
            tercentang.Clear();
            CentangSemuaTampil(false);
        }

        // Spasi (dengan atau tanpa Shift) pada tabel Pratinjau: centang atau batalkan semua baris yang diblok.
        void CentangBlok()
        {
            List<DataGridViewRow> pilih = new List<DataGridViewRow>();
            foreach (DataGridViewRow r in gHasil.SelectedRows) { pilih.Add(r); }
            if (pilih.Count == 0 && gHasil.CurrentRow != null) { pilih.Add(gHasil.CurrentRow); }
            if (pilih.Count == 0) { return; }
            bool semua = true;
            foreach (DataGridViewRow r in pilih) { if (!SudahCentang(r)) { semua = false; break; } }
            foreach (DataGridViewRow r in pilih) { AturCentang(r, !semua); }
            UbahLabelCentang();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData == Keys.Space || keyData == (Keys.Shift | Keys.Space)) && ((gHasil != null && gHasil.Focused) || (gAturan != null && gAturan.Focused)))
            {
                if (gAturan != null && gAturan.Focused) { CentangBlokAturan(); } else { CentangBlok(); }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        string PilihMesinPengecualian(List<string> mesinAda, int jumlah)
        {
            using (Form f = new Form())
            {
                f.Text = "Kecualikan dari mesin";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.ClientSize = new Size(440, 150);
                Label l1 = new Label();
                l1.Text = jumlah + " orang dicentang. Kecualikan dari mesin:";
                l1.AutoSize = true;
                l1.Location = new Point(12, 14);
                f.Controls.Add(l1);
                ComboBox cb = new ComboBox();
                cb.DropDownStyle = ComboBoxStyle.DropDownList;
                cb.Location = new Point(12, 40);
                cb.Width = 416;
                foreach (string m in mesinAda) { cb.Items.Add(m); }
                cb.Items.Add("* (semua mesin: orang ini tidak masuk mesin mana pun)");
                cb.SelectedIndex = 0;
                f.Controls.Add(cb);
                Label l2 = new Label();
                l2.Text = "Dibuat aturan 'kecuali'. Tidak ada yang dikirim ke mesin.";
                l2.AutoSize = true;
                l2.Location = new Point(12, 76);
                f.Controls.Add(l2);
                Button ok = new Button();
                ok.Text = "Lanjut";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(238, 110);
                ok.Size = new Size(90, 28);
                f.Controls.Add(ok);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(338, 110);
                batal.Size = new Size(90, 28);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(this) != DialogResult.OK) { return null; }
                if (cb.SelectedIndex == mesinAda.Count) { return PenempatanDb.Semua; }
                return mesinAda[cb.SelectedIndex];
            }
        }

        void KecualikanDicentang()
        {
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            List<string> ids = new List<string>();
            foreach (string id in tercentang) { if (Peta().ContainsKey(id)) { ids.Add(id); } }
            ids.Sort(BandingId);
            if (ids.Count == 0) { MessageBox.Show("Centang minimal satu orang dulu.", "Penempatan"); return; }
            List<string> mesinAda = new List<string>();
            foreach (string id in ids)
            {
                foreach (string m in Peta()[id]) { if (!mesinAda.Contains(m)) { mesinAda.Add(m); } }
            }
            mesinAda.Sort(StringComparer.OrdinalIgnoreCase);
            string mesinPilih = PilihMesinPengecualian(mesinAda, ids.Count);
            if (mesinPilih == null) { return; }
            string tujuanTeks = mesinPilih == PenempatanDb.Semua ? "semua mesin" : "mesin " + mesinPilih;
            string tanya = "Kecualikan " + ids.Count + " orang dari " + tujuanTeks + "?" + "\r\n\r\n"
                + "Dibuat aturan 'kecuali' per orang. Bisa dibatalkan dengan menghapus aturan itu di tab Aturan. "
                + "Tidak ada yang dikirim ke mesin.";
            if (MessageBox.Show(tanya, "Kecualikan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }

            int dibuat = 0;
            int ganda = 0;
            int tidakAda = 0;
            int gagal = 0;
            string galatPertama = "";
            bool selesai = false;
            Jalankan(delegate (SQLiteConnection c)
            {
                foreach (string id in ids)
                {
                    if (mesinPilih != PenempatanDb.Semua && !Peta()[id].Contains(mesinPilih)) { tidakAda++; continue; }
                    string p = PenempatanDb.Tambah(c, PenempatanDb.TipeKecuali, id, mesinPilih, false, Pengguna(), Peran.NamaAktif, LihatHapus() ? PenempatanDb.TindakanHapus : PenempatanDb.TindakanKirim);
                    if (p.Length == 0) { dibuat++; tercentang.Remove(id); }
                    else if (p == "Aturan yang sama sudah ada.") { ganda++; tercentang.Remove(id); }
                    else { gagal++; if (galatPertama.Length == 0) { galatPertama = p; } }
                }
                selesai = true;
                return "";
            }, "kecualikan massal", ids.Count + " orang -> " + mesinPilih);
            UbahLabelCentang();
            if (!selesai) { return; }
            string ringkas = "Aturan 'kecuali' dibuat: " + dibuat + ".";
            if (ganda > 0) { ringkas += "\r\nSudah ada sebelumnya: " + ganda + "."; }
            if (tidakAda > 0) { ringkas += "\r\nTidak ada di mesin itu (dilewati): " + tidakAda + "."; }
            if (gagal > 0) { ringkas += "\r\nGagal: " + gagal + " (" + galatPertama + ")"; }
            MessageBox.Show(ringkas, "Kecualikan", MessageBoxButtons.OK, gagal > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        string NamaAturan(PenempatanAturan a)
        {
            if (a.Tipe == PenempatanDb.TipeDepartment) { return ""; }
            if (a.Nilai == PenempatanDb.Semua) { return "(semua orang)"; }
            string n;
            if (namaId.TryGetValue(a.Nilai, out n) && n.Length > 0) { return n; }
            return "(tidak ada di master)";
        }

        List<long> AturanDicentang()
        {
            List<long> l = new List<long>();
            foreach (DataGridViewRow r in gAturan.Rows)
            {
                if (!SudahCentang(r)) { continue; }
                object v = r.Cells[1].Value;
                if (v != null) { l.Add(Convert.ToInt64(v)); }
            }
            return l;
        }

        // Spasi (dengan atau tanpa Shift) pada tab Aturan: centang atau batalkan semua baris yang diblok.
        void CentangBlokAturan()
        {
            List<DataGridViewRow> pilih = new List<DataGridViewRow>();
            foreach (DataGridViewRow r in gAturan.SelectedRows) { pilih.Add(r); }
            if (pilih.Count == 0 && gAturan.CurrentRow != null) { pilih.Add(gAturan.CurrentRow); }
            if (pilih.Count == 0) { return; }
            bool semua = true;
            foreach (DataGridViewRow r in pilih) { if (!SudahCentang(r)) { semua = false; break; } }
            foreach (DataGridViewRow r in pilih) { r.Cells[0].Value = !semua; }
        }

        void HapusAtauMassal()
        {
            List<long> ids = AturanDicentang();
            if (ids.Count == 0) { Hapus(); return; }
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            string tanya = "Hapus " + ids.Count + " aturan yang dicentang?" + "\r\n\r\n"
                + "Hanya aturan di database lokal yang dihapus. Tidak ada data mesin atau HRIS yang tersentuh.";
            if (MessageBox.Show(tanya, "Hapus aturan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
            int dihapus = 0;
            int gagal = 0;
            string galatPertama = "";
            bool selesai = false;
            Jalankan(delegate (SQLiteConnection c)
            {
                foreach (long id in ids)
                {
                    string p = PenempatanDb.Hapus(c, id, Pengguna(), Peran.NamaAktif);
                    if (p.Length == 0) { dihapus++; }
                    else { gagal++; if (galatPertama.Length == 0) { galatPertama = p; } }
                }
                selesai = true;
                return "";
            }, "hapus aturan massal", ids.Count + " aturan");
            if (!selesai) { return; }
            string ringkas = "Aturan dihapus: " + dihapus + ".";
            if (gagal > 0) { ringkas += "\r\nGagal: " + gagal + " (" + galatPertama + ")"; }
            MessageBox.Show(ringkas, "Hapus aturan", MessageBoxButtons.OK, gagal > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void AlihkanAtauMassal()
        {
            List<long> ids = AturanDicentang();
            if (ids.Count == 0) { Alihkan(); return; }
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            bool semuaAktif = true;
            foreach (long id in ids)
            {
                PenempatanAturan a = Cari(id);
                if (a != null && !a.Aktif) { semuaAktif = false; break; }
            }
            bool baru = !semuaAktif;
            int ubah = 0;
            int gagal = 0;
            string galatPertama = "";
            bool selesai = false;
            Jalankan(delegate (SQLiteConnection c)
            {
                foreach (long id in ids)
                {
                    string p = PenempatanDb.SetAktif(c, id, baru, Pengguna(), Peran.NamaAktif);
                    if (p.Length == 0) { ubah++; }
                    else { gagal++; if (galatPertama.Length == 0) { galatPertama = p; } }
                }
                selesai = true;
                return "";
            }, baru ? "aktifkan aturan massal" : "nonaktifkan aturan massal", ids.Count + " aturan");
            if (!selesai || gagal == 0) { return; }
            MessageBox.Show("Berhasil: " + ubah + ". Gagal: " + gagal + " (" + galatPertama + ")", "Aktif / nonaktif", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void GantiTindakan()
        {
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            List<long> ids = AturanDicentang();
            if (ids.Count == 0 && IdTerpilih() > 0) { ids.Add(IdTerpilih()); }
            if (ids.Count == 0) { MessageBox.Show("Pilih atau centang aturan dulu.", "Daftar"); return; }
            bool semuaHapus = true;
            foreach (long id in ids)
            {
                PenempatanAturan a = Cari(id);
                if (a != null && a.Tindakan != PenempatanDb.TindakanHapus) { semuaHapus = false; break; }
            }
            string baru = semuaHapus ? PenempatanDb.TindakanKirim : PenempatanDb.TindakanHapus;
            string tanya = "Ubah " + ids.Count + " aturan menjadi " + baru.ToUpperInvariant() + "?\r\n\r\nHanya database lokal. Tidak ada yang dikirim atau dihapus di mesin.";
            if (MessageBox.Show(tanya, "Ganti tindakan", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            int ubah = 0;
            int gagal = 0;
            string galatPertama = "";
            bool selesai = false;
            Jalankan(delegate (SQLiteConnection c)
            {
                foreach (long id in ids)
                {
                    string p = PenempatanDb.SetTindakan(c, id, baru, Pengguna(), Peran.NamaAktif);
                    if (p.Length == 0) { ubah++; }
                    else { gagal++; if (galatPertama.Length == 0) { galatPertama = p; } }
                }
                selesai = true;
                return "";
            }, "ganti tindakan", ids.Count + " aturan -> " + baru);
            if (!selesai || gagal == 0) { return; }
            MessageBox.Show("Berhasil: " + ubah + ". Gagal: " + gagal + " (" + galatPertama + ")", "Ganti tindakan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void IsiRingkas()
        {
            StringBuilder sb = new StringBuilder();
            string br = "\r\n";
            sb.Append("Aturan aktif            : " + hasil.AturanAktif + " dari " + aturan.Count + br);
            sb.Append("User aktif di master    : " + diag.TotalUser + br);
            sb.Append("ID yang tercakup aturan : " + hasil.PerId.Count + br);
            sb.Append("ID belum masuk aturan   : " + (diag.TotalUser - hasil.PerId.Count) + br);
            sb.Append(br);
            sb.Append("ID masuk daftar hapus   : " + hasil.PerIdHapus.Count + br);
            sb.Append("Konflik kirim/hapus     : " + hasil.Konflik.Count + br);
            sb.Append(br);
            sb.Append("Jumlah ID per mesin (kirim):" + br);
            List<string> mesin = new List<string>(hasil.PerMesin.Keys);
            mesin.Sort(StringComparer.OrdinalIgnoreCase);
            if (mesin.Count == 0) { sb.Append("  (belum ada)" + br); }
            foreach (string m in mesin) { sb.Append("  " + m.PadRight(18) + hasil.PerMesin[m] + br); }
            sb.Append(br);
            sb.Append("Peringatan:" + br);
            sb.Append("  User tanpa department              : " + diag.TanpaDepartment + br);
            sb.Append("  Aturan menunjuk ID yang tidak ada  : " + hasil.AturanIdTidakAda + br);
            sb.Append("  Aturan menunjuk mesin yang tidak ada: " + hasil.AturanMesinTidakAda + br);
            sb.Append("  Department di master yang tidak ada di daftar department: " + diag.DepartmentTidakDikenal.Count + br);
            foreach (string d in diag.DepartmentTidakDikenal) { sb.Append("      " + d + br); }
            txtRingkas.Text = sb.ToString();
        }

        long IdTerpilih()
        {
            if (gAturan.CurrentRow == null) { return 0; }
            object v = gAturan.CurrentRow.Cells[1].Value;
            if (v == null) { return 0; }
            return Convert.ToInt64(v);
        }

        PenempatanAturan Cari(long id)
        {
            foreach (PenempatanAturan a in aturan) { if (a.Id == id) { return a; } }
            return null;
        }

        void Jalankan(Func<SQLiteConnection, string> aksi, string namaAksi, string rincian)
        {
            string pesan;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    pesan = aksi(c);
                }
            }
            catch (Exception ex)
            {
                pesan = "Gagal: " + ex.Message;
            }
            if (pesan.Length > 0)
            {
                MessageBox.Show(pesan, "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AuditLog.Kat = "sistem";
            AuditLog.Tulis("Penempatan " + namaAksi, rincian);
            Muat();
        }

        void Tambah()
        {
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            List<string> dept;
            List<string> mesin;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    dept = PenempatanPilihan.Department(c);
                    mesin = PenempatanPilihan.Mesin(c);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca daftar: " + ex.Message, "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (PenempatanBanyakDialog dlg = new PenempatanBanyakDialog(dept, mesin))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                string tipe = dlg.Tipe;
                List<string> nilaiList = dlg.NilaiList;
                List<string> mesinPilihList = dlg.MesinList;
                string tindakan = dlg.Tindakan;
                bool sub = dlg.SubIkut;
                HasilBanyak hb = new HasilBanyak();
                Jalankan(delegate (SQLiteConnection c) { return PenempatanBanyak.Terapkan(c, tipe, nilaiList, mesinPilihList, sub, Pengguna(), Peran.NamaAktif, hb, tindakan); }, "tambah aturan", tindakan + " " + tipe + " " + nilaiList.Count + " nilai x " + mesinPilihList.Count + " mesin");
                if (hb.Ditambah > 0 || hb.Duplikat > 0) { MessageBox.Show("Aturan baru: " + hb.Ditambah + ". Sudah ada (dilewati): " + hb.Duplikat + ".", "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            }
        }

        void Hapus()
        {
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            long id = IdTerpilih();
            PenempatanAturan a = Cari(id);
            if (a == null) { MessageBox.Show("Pilih satu aturan dulu.", "Penempatan"); return; }
            if (MessageBox.Show("Hapus aturan #" + id + "?" + "\r\n" + PenempatanDb.Uraian(a), "Hapus aturan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
            Jalankan(delegate (SQLiteConnection c) { return PenempatanDb.Hapus(c, id, Pengguna(), Peran.NamaAktif); }, "hapus aturan", "#" + id);
        }

        void Alihkan()
        {
            if (!Peran.Boleh("OnUbahPenempatan")) { return; }
            long id = IdTerpilih();
            PenempatanAturan a = Cari(id);
            if (a == null) { MessageBox.Show("Pilih satu aturan dulu.", "Penempatan"); return; }
            bool baru = !a.Aktif;
            Jalankan(delegate (SQLiteConnection c) { return PenempatanDb.SetAktif(c, id, baru, Pengguna(), Peran.NamaAktif); }, baru ? "aktifkan aturan" : "nonaktifkan aturan", "#" + id);
        }
    }
}