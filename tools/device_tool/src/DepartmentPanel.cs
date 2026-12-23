using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Dialog tambah / ubah department.
    // kunciIdentitas: true untuk department yang sudah ada di HRIS (nama, Company, Is Group tidak boleh diubah).
    public class DepartmentDialog : Form
    {
        TextBox txtNama = new TextBox();
        ComboBox cmbCompany = new ComboBox();
        ComboBox cmbInduk = new ComboBox();
        CheckBox chkGroup = new CheckBox();
        CheckBox chkAktif = new CheckBox();
        Label lblBantu = new Label();
        bool akarKunci;

        public string Nama = "";
        public string Company = "";
        public string Induk = "";
        public int IsGroup;
        public int Aktif = 1;

        public DepartmentDialog(string judul, DeptBaris awal, bool kunciIdentitas, List<string> companies, List<string> grup)
        {
            Text = judul;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 340);

            Label l1 = new Label();
            l1.Text = "Nama";
            l1.AutoSize = true;
            l1.Location = new Point(12, 22);
            txtNama.Location = new Point(110, 18);
            txtNama.Width = 390;

            Label l2 = new Label();
            l2.Text = "Company";
            l2.AutoSize = true;
            l2.Location = new Point(12, 60);
            cmbCompany.DropDownStyle = ComboBoxStyle.DropDown;
            cmbCompany.Location = new Point(110, 56);
            cmbCompany.Width = 390;
            foreach (string cp in companies) { cmbCompany.Items.Add(cp); }

            Label l3 = new Label();
            l3.Text = "Induk";
            l3.AutoSize = true;
            l3.Location = new Point(12, 98);
            cmbInduk.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbInduk.Location = new Point(110, 94);
            cmbInduk.Width = 390;

            chkGroup.Text = "Is Group (boleh punya sub-department)";
            chkGroup.AutoSize = true;
            chkGroup.Location = new Point(110, 132);
            chkAktif.Text = "Aktif";
            chkAktif.AutoSize = true;
            chkAktif.Checked = true;
            chkAktif.Location = new Point(110, 160);

            lblBantu.AutoSize = false;
            lblBantu.Location = new Point(12, 196);
            lblBantu.Size = new Size(488, 86);

            Button ok = new Button();
            ok.Text = "Simpan";
            ok.Size = new Size(100, 30);
            ok.Location = new Point(290, 296);
            ok.Click += delegate { Terima(); };
            Button batal = new Button();
            batal.Text = "Batal";
            batal.Size = new Size(100, 30);
            batal.Location = new Point(400, 296);
            batal.DialogResult = DialogResult.Cancel;

            Controls.Add(l1);
            Controls.Add(txtNama);
            Controls.Add(l2);
            Controls.Add(cmbCompany);
            Controls.Add(l3);
            Controls.Add(cmbInduk);
            Controls.Add(chkGroup);
            Controls.Add(chkAktif);
            Controls.Add(lblBantu);
            Controls.Add(ok);
            Controls.Add(batal);
            CancelButton = batal;

            akarKunci = kunciIdentitas && awal != null && awal.Induk.Length == 0;
            if (akarKunci) { cmbInduk.Items.Add("(akar)"); }
            else { foreach (string g in grup) { cmbInduk.Items.Add(g); } }

            if (awal != null)
            {
                txtNama.Text = awal.Nama;
                cmbCompany.Text = awal.Company;
                chkGroup.Checked = awal.IsGroup != 0;
                chkAktif.Checked = awal.Aktif != 0;
                if (akarKunci) { cmbInduk.SelectedIndex = 0; }
                else
                {
                    int i = cmbInduk.Items.IndexOf(awal.Induk);
                    if (i >= 0) { cmbInduk.SelectedIndex = i; }
                }
            }
            if (kunciIdentitas)
            {
                txtNama.Enabled = false;
                cmbCompany.Enabled = false;
                chkGroup.Enabled = false;
                lblBantu.Text = "Nama, Company, dan Is Group tidak bisa diubah dari sini (dikunci oleh HRIS setelah tersinkron ke ERPNext). "
                    + "Yang bisa diubah: induk dan status aktif. Perubahan disimpan lokal dulu; kirim lewat Push HRIS.";
            }
            else
            {
                lblBantu.Text = "Department baru. Company wajib diisi dan induk harus department berstatus Is Group. "
                    + "Nama dokumen dibentuk server (Nama - singkatan Company). Disimpan lokal dulu; kirim lewat Push HRIS. "
                    + "Department baru juga membuat Department di ERPNext.";
            }
            if (kunciIdentitas) { cmbInduk.Enabled = !akarKunci; }
        }

        void Terima()
        {
            string nama = txtNama.Text.Trim();
            string company = (cmbCompany.Text ?? "").Trim();
            string induk = akarKunci ? "" : Convert.ToString(cmbInduk.SelectedItem ?? "");
            if (txtNama.Enabled && nama.Length == 0)
            {
                MessageBox.Show(this, "Nama belum diisi.", "Department", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbCompany.Enabled && company.Length == 0)
            {
                MessageBox.Show(this, "Company belum diisi.", "Department", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!akarKunci && induk.Length == 0)
            {
                MessageBox.Show(this, "Induk belum dipilih.", "Department", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Nama = nama;
            Company = company;
            Induk = induk;
            IsGroup = chkGroup.Checked ? 1 : 0;
            Aktif = chkAktif.Checked ? 1 : 0;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    // Tab Department: cermin HRIS, perubahan lokal, tarik dari dan unggah ke HRIS.
    public class DepartmentPanel : UserControl
    {
        const string Judul = "Department";
        Func<Store> ambilStore;
        TextBox txtCari;
        DataGridView g;
        Label lblInfo;
        List<DeptBaris> semua = new List<DeptBaris>();

        static string Pengguna()
        {
            return Environment.UserName + "@" + Environment.MachineName + " (" + Peran.NamaAktif + ")";
        }

        public DepartmentPanel(Func<Store> ambilStore)
        {
            this.ambilStore = ambilStore;
            Dock = DockStyle.Fill;
            Padding = new Padding(8);

            FlowLayoutPanel atas = new FlowLayoutPanel();
            atas.Dock = DockStyle.Top;
            atas.AutoSize = true;
            atas.WrapContents = true;
            Label lc = new Label();
            lc.Text = "Cari";
            lc.AutoSize = true;
            lc.Margin = new Padding(3, 9, 3, 0);
            txtCari = new TextBox();
            txtCari.Width = 200;
            txtCari.Margin = new Padding(3, 6, 12, 0);
            txtCari.TextChanged += delegate { Isi(); };
            atas.Controls.Add(lc);
            atas.Controls.Add(txtCari);
            Button bTambah = Gaya.Tombol("Add...", 90, delegate { Tambah(); });
            Gaya.Utama(bTambah);
            atas.Controls.Add(bTambah);
            atas.Controls.Add(Gaya.Tombol("Edit...", 80, delegate { Ubah(); }));
            atas.Controls.Add(Gaya.Tombol("Pull HRIS", 100, delegate { Tarik(); }));
            atas.Controls.Add(Gaya.Tombol("Push HRIS...", 110, delegate { Unggah(); }));
            atas.Controls.Add(Lainnya.Tombol(
                "Department karyawan...", (EventHandler)delegate { if (!Peran.Boleh("OnDeptKaryawan")) { return; } using (DeptKaryawanForm f = new DeptKaryawanForm(this.ambilStore())) { f.ShowDialog(this); } Muat(); },
                "Batalkan perubahan", (EventHandler)delegate { Batalkan(); },
                "Refresh", (EventHandler)delegate { Muat(); }));

            lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 24;
            lblInfo.TextAlign = ContentAlignment.MiddleLeft;

            g = new DataGridView();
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
            g.Columns.Add("kNama", "Department");
            g.Columns.Add("kCompany", "Company");
            g.Columns.Add("kInduk", "Induk");
            g.Columns.Add("kGroup", "Group");
            g.Columns.Add("kAktif", "Aktif");
            g.Columns.Add("kStatus", "Status");
            g.Columns.Add("kCatatan", "Catatan");
            g.Columns[0].Width = 360;
            g.Columns[1].Width = 170;
            g.Columns[2].Width = 260;
            g.Columns[3].Width = 60;
            g.Columns[4].Width = 60;
            g.Columns[5].Width = 110;
            g.Columns[6].Width = 300;
            g.DoubleClick += delegate { Ubah(); };

            Controls.Add(g);
            Controls.Add(lblInfo);
            Controls.Add(atas);
            Muat();
        }

        public void MuatUlang()
        {
            Muat();
        }

        void Muat()
        {
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    semua = DepartmentDb.Baca(c);
                    int menunggu = DepartmentDb.Menunggu(c).Count;
                    string waktu = DepartmentDb.TerakhirDisalin(c);
                    lblInfo.Text = "  " + semua.Count + " department. Perubahan lokal belum diunggah: " + menunggu
                        + ". Salinan HRIS terakhir: " + (waktu.Length == 0 ? "belum pernah (klik Pull HRIS)" : waktu) + ".";
                }
            }
            catch (Exception ex)
            {
                semua = new List<DeptBaris>();
                lblInfo.Text = "  Gagal membaca database lokal: " + ex.Message;
            }
            Isi();
        }

        void Isi()
        {
            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();
            g.SuspendLayout();
            g.Rows.Clear();
            foreach (DeptBaris d in semua)
            {
                if (kata.Length > 0)
                {
                    string gabung = (d.Nama + " " + d.Company + " " + d.Induk + " " + d.Kode + " " + d.Status).ToLowerInvariant();
                    if (gabung.IndexOf(kata, StringComparison.Ordinal) < 0) { continue; }
                }
                string nama = new string(' ', d.Kedalaman * 4) + (d.Kedalaman > 0 ? "- " : "") + d.Nama;
                int i = g.Rows.Add(new object[] { nama, d.Company, d.Induk, d.IsGroup != 0 ? "Ya" : "", d.Aktif != 0 ? "Ya" : "Tidak", d.Status, d.Catatan });
                g.Rows[i].Tag = d;
                if (d.Status == DepartmentDb.StatusBaru) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(226, 240, 217); }
                else if (d.Status == DepartmentDb.StatusDiubah) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 242, 204); }
                else if (d.Status == DepartmentDb.StatusGagal) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(248, 215, 218); }
            }
            g.ResumeLayout();
        }

        DeptBaris Terpilih()
        {
            if (g.CurrentRow == null) { return null; }
            return g.CurrentRow.Tag as DeptBaris;
        }

        void Tambah()
        {
            if (!Peran.Boleh("OnUbahDepartment")) { return; }
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    List<string> grup = DepartmentDb.DaftarGrup(c);
                    if (grup.Count == 0)
                    {
                        MessageBox.Show(this, "Salinan department dari HRIS masih kosong. Klik Pull HRIS dulu.", Judul);
                        return;
                    }
                    using (DepartmentDialog dlg = new DepartmentDialog("Tambah department", null, false, DepartmentDb.DaftarCompany(c), grup))
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                        string galat = DepartmentDb.SimpanBaru(c, 0, dlg.Nama, dlg.Company, dlg.Induk, dlg.IsGroup, dlg.Aktif, Pengguna());
                        if (galat.Length > 0) { MessageBox.Show(this, galat, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                        AuditLog.Kat = "sistem";
                        AuditLog.Tulis("Department tambah (lokal)", dlg.Nama + " / " + dlg.Company);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            Muat();
        }

        void Ubah()
        {
            if (!Peran.Boleh("OnUbahDepartment")) { return; }
            DeptBaris d = Terpilih();
            if (d == null) { MessageBox.Show(this, "Pilih satu department dulu.", Judul); return; }
            bool barulokal = d.Kode.Length == 0;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    using (DepartmentDialog dlg = new DepartmentDialog(barulokal ? "Ubah department baru (lokal)" : "Ubah department", d, !barulokal,
                        DepartmentDb.DaftarCompany(c), DepartmentDb.DaftarGrup(c)))
                    {
                        if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                        string galat;
                        if (barulokal) { galat = DepartmentDb.SimpanBaru(c, d.IdUbah, dlg.Nama, dlg.Company, dlg.Induk, dlg.IsGroup, dlg.Aktif, Pengguna()); }
                        else { galat = DepartmentDb.SimpanUbah(c, d.Kode, dlg.Induk, dlg.Aktif, Pengguna()); }
                        if (galat.Length > 0) { MessageBox.Show(this, galat, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                        AuditLog.Kat = "sistem";
                        AuditLog.Tulis("Department ubah (lokal)", barulokal ? dlg.Nama : d.Kode);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            Muat();
        }

        void Batalkan()
        {
            if (!Peran.Boleh("OnUbahDepartment")) { return; }
            DeptBaris d = Terpilih();
            if (d == null || d.IdUbah == 0) { MessageBox.Show(this, "Pilih department yang punya perubahan lokal (berwarna).", Judul); return; }
            if (MessageBox.Show(this, "Batalkan perubahan lokal untuk \"" + d.Nama + "\"?", Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault())) { DepartmentDb.Batalkan(c, d.IdUbah); }
                AuditLog.Kat = "sistem";
                AuditLog.Tulis("Department batalkan (lokal)", d.Nama);
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            Muat();
        }

        // Menarik department dari HRIS dan mengganti cermin. Mengembalikan "" bila berhasil.
        string AmbilDanSimpan(Store st, out int dibersihkan)
        {
            dibersihkan = 0;
            SalinanHris h = new SalinanHris();
            string galat = DepartmentApi.Ambil(st, h);
            if (galat.Length > 0) { return galat; }
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    dibersihkan = DepartmentDb.GantiCermin(c, h.Department, DateTime.Now);
                }
            }
            catch (Exception ex) { return "Gagal menyimpan salinan: " + ex.Message; }
            return "";
        }

        void Tarik()
        {
            if (!Peran.Boleh("OnTarikDepartment")) { return; }
            int menunggu = 0;
            try { using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault())) { menunggu = DepartmentDb.Menunggu(c).Count; } }
            catch (Exception) { }
            string tanya = "Tarik daftar department dari HRIS dan ganti salinan lokal?\r\n\r\n"
                + (menunggu > 0 ? "Ada " + menunggu + " perubahan lokal yang belum diunggah. Perubahan itu TIDAK dihapus; yang sudah sama dengan HRIS dibersihkan otomatis." : "Tidak ada perubahan lokal yang menunggu.");
            if (MessageBox.Show(this, tanya, Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
            Cursor lama = Cursor;
            Cursor = Cursors.WaitCursor;
            string galat;
            int bersih;
            try { galat = AmbilDanSimpan(ambilStore(), out bersih); }
            finally { Cursor = lama; }
            AuditLog.Kat = "sistem";
            if (galat.Length > 0)
            {
                AuditLog.Tulis("Department tarik", "gagal: " + KirimHris.Potong(galat, 200));
                MessageBox.Show(this, galat, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                AuditLog.Tulis("Department tarik", "berhasil, perubahan lokal dibersihkan " + bersih);
                MessageBox.Show(this, "Salinan department diperbarui." + (bersih > 0 ? "\r\nPerubahan lokal yang sudah sama dengan HRIS dibersihkan: " + bersih + "." : ""), Judul);
            }
            Muat();
        }

        void Unggah()
        {
            if (!Peran.Boleh("OnUnggahDepartment")) { return; }
            List<DeptUbah> daftar;
            try { using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault())) { daftar = DepartmentDb.Menunggu(c); } }
            catch (Exception ex) { MessageBox.Show(this, "Gagal membaca perubahan lokal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (daftar.Count == 0) { MessageBox.Show(this, "Tidak ada perubahan lokal yang menunggu diunggah.", Judul); return; }
            int nBaru = 0;
            foreach (DeptUbah u in daftar) { if (u.Aksi == "baru") { nBaru++; } }
            if (MessageBox.Show(this,
                "Unggah " + daftar.Count + " perubahan ke HRIS (" + nBaru + " department baru, " + (daftar.Count - nBaru) + " perubahan induk/aktif)?\r\n\r\n"
                + "Langkah pertama adalah uji kering: tidak ada yang ditulis ke HRIS sampai kamu mengonfirmasi sekali lagi.",
                Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }

            Store st = ambilStore();
            string oleh = Pengguna();
            AuditLog.Kat = "sistem";
            List<HasilUnggahBaris> uji = new List<HasilUnggahBaris>();
            Cursor lama = Cursor;
            Cursor = Cursors.WaitCursor;
            string galat;
            try { galat = DepartmentApi.Unggah(st, daftar, true, oleh, uji); }
            finally { Cursor = lama; }
            if (galat.Length > 0)
            {
                AuditLog.Tulis("Department unggah", "uji kering gagal: " + KirimHris.Potong(galat, 200));
                MessageBox.Show(this, galat, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int gagalUji = 0;
            StringBuilder sb = new StringBuilder();
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    for (int i = 0; i < daftar.Count; i++)
                    {
                        if (uji[i].Ok) { continue; }
                        gagalUji++;
                        DepartmentDb.TandaiHasil(c, daftar[i].Id, false, uji[i].Pesan, DateTime.Now);
                        if (gagalUji <= 12) { sb.Append("\r\n- " + (daftar[i].Aksi == "baru" ? daftar[i].Nama : daftar[i].Kode) + ": " + uji[i].Pesan); }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal mencatat hasil uji: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (gagalUji > 0)
            {
                AuditLog.Tulis("Department unggah", "uji kering: " + gagalUji + " dari " + daftar.Count + " ditolak");
                MessageBox.Show(this, "Uji kering menolak " + gagalUji + " dari " + daftar.Count + " perubahan. Tidak ada yang ditulis ke HRIS." + sb + "\r\n\r\nPerbaiki atau batalkan baris bertanda merah, lalu coba lagi.", Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Muat();
                return;
            }
            if (MessageBox.Show(this,
                "Uji kering lolos untuk " + daftar.Count + " perubahan.\r\n\r\nUnggah SUNGGUHAN sekarang? Ini mengubah HRIS" + (nBaru > 0 ? " dan membuat " + nBaru + " Department baru di ERPNext (sinkron otomatis)" : "") + ".",
                Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                AuditLog.Tulis("Department unggah", "uji kering lolos, unggah dibatalkan pengguna");
                Muat();
                return;
            }

            List<HasilUnggahBaris> nyata = new List<HasilUnggahBaris>();
            Cursor = Cursors.WaitCursor;
            try { galat = DepartmentApi.Unggah(st, daftar, false, oleh, nyata); }
            finally { Cursor = lama; }
            if (galat.Length > 0)
            {
                AuditLog.Tulis("Department unggah", "GAGAL: " + KirimHris.Potong(galat, 200));
                MessageBox.Show(this, galat + "\r\n\r\nKeadaan di HRIS tidak diketahui. Klik Pull HRIS untuk melihat keadaan terbaru sebelum mengulang.", Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int ok = 0;
            int gagal = 0;
            StringBuilder sb2 = new StringBuilder();
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    for (int i = 0; i < daftar.Count; i++)
                    {
                        DepartmentDb.TandaiHasil(c, daftar[i].Id, nyata[i].Ok, nyata[i].Pesan, DateTime.Now);
                        if (nyata[i].Ok) { ok++; }
                        else
                        {
                            gagal++;
                            if (gagal <= 12) { sb2.Append("\r\n- " + (daftar[i].Aksi == "baru" ? daftar[i].Nama : daftar[i].Kode) + ": " + nyata[i].Pesan); }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Hasil diterima tetapi gagal dicatat lokal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            AuditLog.Tulis("Department unggah", "berhasil " + ok + ", gagal " + gagal);

            int bersih;
            Cursor = Cursors.WaitCursor;
            string galatTarik;
            try { galatTarik = AmbilDanSimpan(st, out bersih); }
            finally { Cursor = lama; }
            string ringkas = "Berhasil: " + ok + ". Gagal: " + gagal + "." + sb2
                + (galatTarik.Length > 0 ? "\r\n\r\nSalinan belum diperbarui otomatis: " + galatTarik : "\r\n\r\nSalinan HRIS sudah diperbarui.");
            MessageBox.Show(this, ringkas, Judul, MessageBoxButtons.OK, gagal > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            Muat();
        }
    }
}