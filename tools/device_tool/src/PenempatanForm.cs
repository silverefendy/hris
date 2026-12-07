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
            Text = "Tambah aturan penempatan";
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
                MessageBox.Show("Department atau ID belum diisi.", "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            for (int i = 0; i < kolom.Length; i++) { g.Columns.Add("k" + i, kolom[i]); }
            return g;
        }

        public PenempatanForm()
        {
            Text = "Penempatan user ke mesin";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1100, 620);
            MinimumSize = new Size(900, 420);
            Padding = new Padding(8);

            FlowLayoutPanel atas = new FlowLayoutPanel();
            atas.Dock = DockStyle.Top;
            atas.Height = 42;
            atas.WrapContents = false;
            atas.Controls.Add(Gaya.Tombol("Tambah aturan...", 130, delegate { Tambah(); }));
            atas.Controls.Add(Gaya.Tombol("Hapus", 80, delegate { Hapus(); }));
            atas.Controls.Add(Gaya.Tombol("Aktif / nonaktif", 120, delegate { Alihkan(); }));
            atas.Controls.Add(Gaya.Tombol("Muat ulang", 100, delegate { Muat(); }));
            Label cat = new Label();
            cat.Text = "Hanya hitungan. Belum ada yang dikirim ke mesin.";
            cat.AutoSize = true;
            cat.Margin = new Padding(16, 9, 0, 0);
            atas.Controls.Add(cat);

            TabControl tab = new TabControl();
            tab.Dock = DockStyle.Fill;
            TabPage pAturan = new TabPage("Aturan");
            TabPage pHasil = new TabPage("Pratinjau per orang");
            TabPage pRingkas = new TabPage("Ringkasan");

            gAturan = BuatGrid(new string[] { "ID", "Tipe", "Department / ID", "Mesin", "Sub-dept", "Status", "Dibuat", "Oleh" });
            pAturan.Controls.Add(gAturan);

            gHasil = BuatGrid(new string[] { "ID", "Nama", "Department", "Jumlah mesin", "Mesin" });
            Panel barCari = new Panel();
            barCari.Dock = DockStyle.Top;
            barCari.Height = 34;
            Label lc = new Label();
            lc.Text = "Cari";
            lc.AutoSize = true;
            lc.Location = new Point(4, 9);
            txtCari = new TextBox();
            txtCari.Location = new Point(40, 6);
            txtCari.Width = 260;
            txtCari.TextChanged += delegate { IsiHasil(); };
            barCari.Controls.Add(lc);
            barCari.Controls.Add(txtCari);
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
                    }
                }
                IsiAturan();
                IsiHasil();
                IsiRingkas();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat: " + ex.Message, "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                gAturan.Rows.Add(a.Id, a.Tipe, a.Nilai, a.Mesin == PenempatanDb.Semua ? "* (semua)" : a.Mesin, sub, a.Aktif ? "aktif" : "nonaktif", a.Dibuat, a.Oleh);
            }
        }

        static int BandingId(string a, string b)
        {
            long x;
            long y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) { return x.CompareTo(y); }
            return string.CompareOrdinal(a, b);
        }

        void IsiHasil()
        {
            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();
            List<string> ids = new List<string>(hasil.PerId.Keys);
            ids.Sort(BandingId);
            gHasil.Rows.Clear();
            foreach (string id in ids)
            {
                string nama;
                string dept;
                hasil.NamaId.TryGetValue(id, out nama);
                hasil.DeptId.TryGetValue(id, out dept);
                string mesin = string.Join(", ", hasil.PerId[id].ToArray());
                if (kata.Length > 0 && (id + " " + nama + " " + dept + " " + mesin).ToLowerInvariant().IndexOf(kata) < 0) { continue; }
                gHasil.Rows.Add(id, nama, dept, hasil.PerId[id].Count, mesin);
            }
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
            sb.Append("Jumlah ID per mesin:" + br);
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
            object v = gAturan.CurrentRow.Cells[0].Value;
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
                MessageBox.Show(pesan, "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show("Gagal membaca daftar: " + ex.Message, "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (PenempatanDialog dlg = new PenempatanDialog(dept, mesin))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                string tipe = dlg.Tipe;
                string nilai = dlg.Nilai;
                string mesinPilih = dlg.Mesin;
                bool sub = dlg.SubIkut;
                Jalankan(delegate (SQLiteConnection c) { return PenempatanDb.Tambah(c, tipe, nilai, mesinPilih, sub, Pengguna(), Peran.NamaAktif); }, "tambah aturan", tipe + " " + nilai + " -> " + mesinPilih);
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