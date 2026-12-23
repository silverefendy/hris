using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class HasilBanyak
    {
        public int Ditambah;
        public int Duplikat;
    }

    // Tambah pembagian (aturan) banyak sekaligus: satu aturan per kombinasi nilai x mesin.
    // Duplikat dilewati. Tidak mengubah skema. Tidak menyentuh mesin.
    public static class PenempatanBanyak
    {
        public const string PesanDuplikat = "Aturan yang sama sudah ada.";

        // Pemisah: titik koma atau baris baru. Koma dan spasi BUKAN pemisah
        // (nama bisa memuat koma, misalnya gelar ",SE", dan spasi).
        public static List<string> PecahId(string teks)
        {
            List<string> hasil = new List<string>();
            HashSet<string> lihat = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (teks == null) { return hasil; }
            string[] bagian = teks.Split(new char[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string b in bagian)
            {
                string s = b.Trim();
                if (s.Length > 0 && lihat.Add(s)) { hasil.Add(s); }
            }
            return hasil;
        }

        // Mengembalikan "" bila selesai, atau pesan galat. Duplikat bukan galat.
        public static string Terapkan(SQLiteConnection c, string tipe, List<string> nilai, List<string> mesin,
            bool subIkut, string pengguna, string peran, HasilBanyak h, string tindakan = "kirim")
        {
            if (nilai == null || nilai.Count == 0 || mesin == null || mesin.Count == 0) { return "Tidak ada kombinasi untuk disimpan."; }
            foreach (string n in nilai)
            {
                foreach (string m in mesin)
                {
                    string r = PenempatanDb.Tambah(c, tipe, n, m, subIkut, pengguna, peran, tindakan) ?? "";
                    if (r.Length == 0) { h.Ditambah++; }
                    else if (r == PesanDuplikat) { h.Duplikat++; }
                    else { return "Berhenti pada " + n + " -> " + m + ": " + r + " (sudah ditambah " + h.Ditambah + ")."; }
                }
            }
            return "";
        }
    }

    // Daftar orang (ID, nama, department) untuk dialog. Hanya membaca database lokal.
    // Nama kolom dideteksi lewat PRAGMA table_info agar tidak bergantung pada definisi view.
    public static class PenempatanOrang
    {
        static List<string> Kolom(SQLiteConnection c, string nama)
        {
            List<string> l = new List<string>();
            using (SQLiteCommand q = new SQLiteCommand("PRAGMA table_info(" + nama + ")", c))
            using (SQLiteDataReader r = q.ExecuteReader())
            {
                while (r.Read()) { l.Add(Convert.ToString(r["name"]).ToLowerInvariant()); }
            }
            return l;
        }

        static string Pilih(List<string> kol, string[] persis, string mengandung)
        {
            foreach (string p in persis) { if (kol.Contains(p)) { return p; } }
            foreach (string k in kol) { if (k.IndexOf(mengandung, StringComparison.Ordinal) >= 0) { return k; } }
            return null;
        }

        static List<string[]> Jalankan(SQLiteConnection c, string sql)
        {
            List<string[]> hasil = new List<string[]>();
            using (SQLiteCommand q = new SQLiteCommand(sql, c))
            using (SQLiteDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    string id = (Convert.ToString(r.GetValue(0)) ?? "").Trim();
                    if (id.Length == 0) { continue; }
                    hasil.Add(new string[] { id, (Convert.ToString(r.GetValue(1)) ?? "").Trim(), (Convert.ToString(r.GetValue(2)) ?? "").Trim() });
                }
            }
            return hasil;
        }

        // Gabungan: nama dan department dari salinan HRIS (karyawan_hris) didahulukan,
        // lalu data aplikasi lama, lalu nama di mesin. Bila query gagal, memakai BacaDasar.
        public static List<string[]> Baca(SQLiteConnection c)
        {
            List<string[]> hasil = new List<string[]>();
            try
            {
                string sql = "SELECT v.id, "
                    + "COALESCE(NULLIF(TRIM(h.nama), ''), NULLIF(TRIM(v.nama), ''), NULLIF(TRIM(v.nama_di_mesin), ''), ''), "
                    + "COALESCE(NULLIF(TRIM(h.department), ''), NULLIF(TRIM(v.departemen), ''), '') "
                    + "FROM v_karyawan_lokal v "
                    + "LEFT JOIN (SELECT CAST(id_finger AS TEXT) AS idf, MAX(nama) AS nama, MAX(department) AS department "
                    + "FROM karyawan_hris GROUP BY CAST(id_finger AS TEXT)) h "
                    + "ON h.idf = CAST(v.id AS TEXT)";
                hasil = Jalankan(c, sql);
            }
            catch (Exception) { hasil = new List<string[]>(); }

            if (hasil.Count == 0) { return BacaDasar(c); }

            hasil.Sort(delegate (string[] a, string[] b)
            {
                long x, y;
                bool ax = long.TryParse(a[0], out x);
                bool by = long.TryParse(b[0], out y);
                if (ax && by) { return x.CompareTo(y); }
                if (ax) { return -1; }
                if (by) { return 1; }
                return string.Compare(a[0], b[0], StringComparison.OrdinalIgnoreCase);
            });
            return hasil;
        }

        static List<string[]> BacaDasar(SQLiteConnection c)
        {
            List<string[]> hasil = new List<string[]>();
            try
            {
                List<string> kol = Kolom(c, "v_karyawan_lokal");
                if (kol.Contains("id"))
                {
                    string kNama = Pilih(kol, new string[] { "nama" }, "nama");
                    string kDept = Pilih(kol, new string[] { "department", "departemen" }, "dept");
                    string sql = "SELECT id, " + (kNama == null ? "''" : "\"" + kNama + "\"") + ", " + (kDept == null ? "''" : "\"" + kDept + "\"") + " FROM v_karyawan_lokal";
                    hasil = Jalankan(c, sql);
                }
            }
            catch (Exception) { hasil = new List<string[]>(); }

            if (hasil.Count == 0)
            {
                try { hasil = Jalankan(c, "SELECT id, MAX(nama), '' FROM user_mesin GROUP BY id"); }
                catch (Exception) { hasil = new List<string[]>(); }
            }

            hasil.Sort(delegate (string[] a, string[] b)
            {
                long x, y;
                bool ax = long.TryParse(a[0], out x);
                bool by = long.TryParse(b[0], out y);
                if (ax && by) { return x.CompareTo(y); }
                if (ax) { return -1; }
                if (by) { return 1; }
                return string.Compare(a[0], b[0], StringComparison.OrdinalIgnoreCase);
            });
            return hasil;
        }
    }

    public class PenempatanBanyakDialog : Form
    {
        static readonly string[] TipeDb = { "department", "orang", "kecuali" };
        static readonly string[] TipeLabel = { "Per Department", "Per Orang", "Kecualikan" };

        ComboBox cmbTipe = new ComboBox();
        ComboBox cmbTindakan = new ComboBox();
        TextBox txtCari = new TextBox();
        ListView lv = new ListView();
        Button bTambah = new Button();
        Button bHapus = new Button();
        Label lblDipilih = new Label();
        ListBox lbPilih = new ListBox();
        Label lblManual = new Label();
        TextBox txtManual = new TextBox();
        CheckedListBox clbMesin = new CheckedListBox();
        CheckBox chkSub = new CheckBox();
        Label lblBantu = new Label();

        List<string[]> daftarOrang = new List<string[]>();
        List<string[]> daftarDept = new List<string[]>();
        List<string>[] pilih = new List<string>[] { new List<string>(), new List<string>(), new List<string>() };
        Dictionary<string, string>[] tampil = new Dictionary<string, string>[] {
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) };

        public string Tipe = "";
        public string Tindakan = "kirim";
        public List<string> NilaiList = new List<string>();
        public List<string> MesinList = new List<string>();
        public bool SubIkut = true;

        int Idx { get { return cmbTipe.SelectedIndex < 0 ? 0 : cmbTipe.SelectedIndex; } }

        public PenempatanBanyakDialog(List<string> departments, List<string> mesinList)
        {
            if (departments != null) { foreach (string d in departments) { daftarDept.Add(new string[] { d }); } }
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    daftarOrang = PenempatanOrang.Baca(c);
                }
            }
            catch (Exception) { daftarOrang = new List<string[]>(); }

            Text = "Tambah ke Daftar";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(700, 690);

            Label l1 = new Label();
            l1.Text = "Tipe";
            l1.AutoSize = true;
            l1.Location = new Point(12, 18);
            cmbTipe.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTipe.Items.AddRange(new object[] { TipeLabel[0], TipeLabel[1], TipeLabel[2] });
            cmbTipe.Location = new Point(110, 14);
            cmbTipe.Width = 220;

            Label l2 = new Label();
            l2.Text = "Cari";
            l2.AutoSize = true;
            l2.Location = new Point(12, 52);
            txtCari.Location = new Point(110, 48);
            txtCari.Width = 570;
            txtCari.TextChanged += delegate { IsiTabel(); };

            lv.Location = new Point(110, 78);
            lv.Size = new Size(570, 170);
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.MultiSelect = true;
            lv.HideSelection = false;
            lv.GridLines = true;
            lv.DoubleClick += delegate { TambahkanTerpilih(); };
            lv.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Control && e.KeyCode == Keys.A)
                {
                    lv.BeginUpdate();
                    foreach (ListViewItem it in lv.Items) { it.Selected = true; }
                    lv.EndUpdate();
                    e.SuppressKeyPress = true;
                }
            };

            bTambah.Text = "Tambahkan yang diblok";
            bTambah.Location = new Point(110, 252);
            bTambah.Size = new Size(220, 28);
            bTambah.Click += delegate { TambahkanTerpilih(); };
            bHapus.Text = "Hapus dari pilihan";
            bHapus.Location = new Point(340, 252);
            bHapus.Size = new Size(200, 28);
            bHapus.Click += delegate { HapusDariPilihan(); };

            lblDipilih.AutoSize = true;
            lblDipilih.Location = new Point(12, 292);
            lbPilih.Location = new Point(110, 288);
            lbPilih.Size = new Size(570, 100);
            lbPilih.SelectionMode = SelectionMode.MultiExtended;
            lbPilih.HorizontalScrollbar = true;

            lblManual.Text = "Ketik manual";
            lblManual.AutoSize = true;
            lblManual.Location = new Point(12, 402);
            txtManual.Location = new Point(110, 398);
            txtManual.Width = 570;

            Label l3 = new Label();
            l3.Text = "Mesin";
            l3.AutoSize = true;
            l3.Location = new Point(12, 440);
            clbMesin.Location = new Point(110, 436);
            clbMesin.Size = new Size(570, 110);
            clbMesin.CheckOnClick = true;
            clbMesin.Items.Add("* (semua mesin)");
            if (mesinList != null) { foreach (string m in mesinList) { clbMesin.Items.Add(m); } }

            chkSub.Text = "Sub-department ikut";
            chkSub.Checked = true;
            chkSub.AutoSize = true;
            chkSub.Location = new Point(110, 552);

            lblBantu.AutoSize = false;
            lblBantu.Location = new Point(12, 580);
            lblBantu.Size = new Size(668, 56);

            Button ok = new Button();
            ok.Text = "Simpan";
            ok.Size = new Size(100, 30);
            ok.Location = new Point(470, 648);
            ok.Click += delegate { Simpan(); };
            Button batal = new Button();
            batal.Text = "Batal";
            batal.Size = new Size(100, 30);
            batal.Location = new Point(580, 648);
            batal.DialogResult = DialogResult.Cancel;

            Label lTindakan = new Label();
            lTindakan.Text = "Tindakan";
            lTindakan.AutoSize = true;
            lTindakan.Location = new Point(350, 18);
            cmbTindakan.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTindakan.Items.AddRange(new object[] { "Kirim (harus ada di mesin)", "Hapus (tidak boleh ada di mesin)" });
            cmbTindakan.SelectedIndex = 0;
            cmbTindakan.Location = new Point(420, 14);
            cmbTindakan.Width = 260;
            Controls.Add(lTindakan);
            Controls.Add(cmbTindakan);

            Controls.Add(l1);
            Controls.Add(cmbTipe);
            Controls.Add(l2);
            Controls.Add(txtCari);
            Controls.Add(lv);
            Controls.Add(bTambah);
            Controls.Add(bHapus);
            Controls.Add(lblDipilih);
            Controls.Add(lbPilih);
            Controls.Add(lblManual);
            Controls.Add(txtManual);
            Controls.Add(l3);
            Controls.Add(clbMesin);
            Controls.Add(chkSub);
            Controls.Add(lblBantu);
            Controls.Add(ok);
            Controls.Add(batal);
            CancelButton = batal;

            cmbTipe.SelectedIndexChanged += delegate { Segarkan(); };
            cmbTipe.SelectedIndex = 0;
        }

        void Segarkan()
        {
            int t = Idx;
            bool dept = (t == 0);
            lv.Columns.Clear();
            if (dept)
            {
                lv.Columns.Add("Department", 540);
            }
            else
            {
                lv.Columns.Add("ID", 80);
                lv.Columns.Add("Nama", 240);
                lv.Columns.Add("Department", 230);
            }
            lblManual.Visible = !dept;
            txtManual.Visible = !dept;
            chkSub.Enabled = dept;
            if (dept)
            {
                lblBantu.Text = "Blok satu atau banyak department (Ctrl+klik atau Shift+klik), lalu klik Tambahkan. Setiap department yang dipilih digabung dengan setiap mesin yang dicentang. Duplikat dilewati.";
            }
            else if (t == 1)
            {
                lblBantu.Text = "Cari berdasarkan ID, nama, atau department. Blok banyak baris (Ctrl+klik, Shift+klik, atau Ctrl+A), lalu klik Tambahkan. Atau ketik manual: pisahkan dengan titik koma (;). Tulis * untuk semua orang.";
            }
            else
            {
                lblBantu.Text = "Mengeluarkan orang dari mesin yang dicentang, walaupun pembagian lain memasukkannya. Pilih dari daftar atau ketik ID manual, pisahkan dengan titik koma (;).";
            }
            IsiTabel();
            IsiPilihan();
        }

        void IsiTabel()
        {
            int t = Idx;
            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();
            List<string[]> sumber = (t == 0) ? daftarDept : daftarOrang;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (string[] row in sumber)
            {
                if (kata.Length > 0)
                {
                    bool cocok = false;
                    foreach (string f in row) { if (f.ToLowerInvariant().IndexOf(kata, StringComparison.Ordinal) >= 0) { cocok = true; break; } }
                    if (!cocok) { continue; }
                }
                ListViewItem it = new ListViewItem(row[0]);
                for (int i = 1; i < row.Length; i++) { it.SubItems.Add(row[i]); }
                it.Tag = row;
                lv.Items.Add(it);
            }
            lv.EndUpdate();
        }

        void IsiPilihan()
        {
            int t = Idx;
            lbPilih.BeginUpdate();
            lbPilih.Items.Clear();
            foreach (string k in pilih[t])
            {
                string teks;
                if (!tampil[t].TryGetValue(k, out teks)) { teks = k; }
                lbPilih.Items.Add(teks);
            }
            lbPilih.EndUpdate();
            lblDipilih.Text = "Dipilih (" + pilih[t].Count + ")";
        }

        void TambahkanTerpilih()
        {
            int t = Idx;
            foreach (ListViewItem it in lv.SelectedItems)
            {
                string[] row = (string[])it.Tag;
                string key = row[0];
                if (tampil[t].ContainsKey(key)) { continue; }
                string teks = key;
                if (t != 0 && row.Length > 1 && row[1].Length > 0) { teks = key + "   " + row[1]; }
                tampil[t][key] = teks;
                pilih[t].Add(key);
            }
            IsiPilihan();
        }

        void HapusDariPilihan()
        {
            int t = Idx;
            List<int> hapus = new List<int>();
            foreach (int i in lbPilih.SelectedIndices) { hapus.Add(i); }
            hapus.Sort();
            for (int j = hapus.Count - 1; j >= 0; j--)
            {
                string key = pilih[t][hapus[j]];
                pilih[t].RemoveAt(hapus[j]);
                tampil[t].Remove(key);
            }
            IsiPilihan();
        }

        void Simpan()
        {
            int t = Idx;
            string tipe = TipeDb[t];
            List<string> nilai = new List<string>(pilih[t]);
            if (t != 0)
            {
                HashSet<string> lihat = new HashSet<string>(nilai, StringComparer.OrdinalIgnoreCase);
                foreach (string s in PenempatanBanyak.PecahId(txtManual.Text))
                {
                    if (lihat.Add(s)) { nilai.Add(s); }
                }
            }

            List<string> mesin = new List<string>();
            if (clbMesin.GetItemChecked(0)) { mesin.Add("*"); }
            else
            {
                for (int i = 1; i < clbMesin.Items.Count; i++)
                {
                    if (clbMesin.GetItemChecked(i)) { mesin.Add(Convert.ToString(clbMesin.Items[i])); }
                }
            }

            if (nilai.Count == 0)
            {
                MessageBox.Show(this, "Department atau orang belum dipilih.", "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (mesin.Count == 0)
            {
                MessageBox.Show(this, "Pilih minimal satu mesin, atau * (semua mesin).", "Distribusi karyawan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int kombinasi = nilai.Count * mesin.Count;
            if (kombinasi > 50)
            {
                if (MessageBox.Show(this, "Ini akan membuat sampai " + kombinasi + " aturan (" + nilai.Count + " x " + mesin.Count + "). Lanjutkan?",
                    "Distribusi karyawan", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            }

            string tindakan = cmbTindakan.SelectedIndex == 1 ? PenempatanDb.TindakanHapus : PenempatanDb.TindakanKirim;
            if (tindakan == PenempatanDb.TindakanHapus)
            {
                string tanya = "Masukkan ke daftar HAPUS?\r\n\r\n" + nilai.Count + " pilihan x " + mesin.Count + " mesin."
                    + (mesin.Contains("*") || nilai.Contains("*") ? "\r\nPERHATIAN: pilihan ini memuat * (semua)." : "")
                    + "\r\n\r\nBelum ada yang dihapus dari mesin.";
                if (MessageBox.Show(this, tanya, "Daftar hapus", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            }
            Tindakan = tindakan;

            Tipe = tipe;
            NilaiList = nilai;
            MesinList = mesin;
            SubIkut = chkSub.Enabled && chkSub.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}