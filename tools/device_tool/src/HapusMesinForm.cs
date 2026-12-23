using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class HasilHapusBatch
    {
        public string Galat = "";
        public List<HasilHapusUser> Hasil = new List<HasilHapusUser>();
    }

    // Colokan antara layar hapus dan mesin/database. Layar tidak menyentuh mesin langsung.
    public class HapusMesinKonteks
    {
        public string NamaMesin = "";
        // id -> nama untuk semua user di mesin. null bila gagal membaca.
        public Func<Dictionary<string, string>> TarikUserDiMesin;
        // dari daftar ID, mengembalikan ID yang punya cadangan di master. null bila gagal.
        public Func<List<string>, HashSet<string>> CekCadangan;
        // menghapus (parameter: ID, nonaktifkan mesin) dan sudah termasuk verifikasi sambungan baru.
        public Func<List<string>, bool, HasilHapusBatch> Hapus;
        public Action<string> Catat;
        public HashSet<string> Admin = new HashSet<string>();
        public Func<DataKelompok> BacaKelompok;
    }

    public class KetikNamaMesinHapusDialog : Form
    {
        TextBox tb = new TextBox();
        public string Isi { get { return tb.Text; } }

        public KetikNamaMesinHapusDialog(string namaMesin, int jumlah)
        {
            Text = "Konfirmasi 2 dari 2";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(430, 160);

            Label l = new Label();
            l.Left = 14; l.Top = 12; l.Width = 402; l.Height = 64;
            l.Text = "Anda akan MENGHAPUS " + jumlah + " user (beserta sidik jarinya) dari mesin " + namaMesin
                + ". Tidak bisa dibatalkan.\r\nKetik nama mesin persis untuk melanjutkan:";
            tb.Left = 14; tb.Top = 84; tb.Width = 402;

            Button ok = new Button();
            ok.Text = "Hapus";
            ok.DialogResult = DialogResult.OK;
            ok.Left = 232; ok.Top = 118; ok.Width = 88; ok.Height = 30;
            Button batal = new Button();
            batal.Text = "Batal";
            batal.DialogResult = DialogResult.Cancel;
            batal.Left = 328; batal.Top = 118; batal.Width = 88; batal.Height = 30;

            Controls.Add(l);
            Controls.Add(tb);
            Controls.Add(ok);
            Controls.Add(batal);
            CancelButton = batal;   // sengaja tanpa AcceptButton: Enter tidak boleh menghapus
            ActiveControl = tb;
        }
    }

    // K2 tahap 3: layar hapus user dari SATU mesin. Administrator saja. Tahap awal: hanya ID uji 999xx.
    public class HapusMesinForm : Form
    {
        readonly HapusMesinKonteks k;
        readonly bool izin;
        CheckBox chkNonaktif = new CheckBox();
        CheckBox chkTanpa = new CheckBox();
        NumericUpDown nud = new NumericUpDown();
        Button btnTarik = new Button();
        Button btnSemua = new Button();
        Button btnKosong = new Button();
        Button btnHapus = new Button();
        Button btnTutup = new Button();
        ListView lv = new ListView();
        Label lblRingkas = new Label();

        List<CalonHapus> calonTerakhir;
        HashSet<string> idDiMesinTerakhir;
        bool sedangIsi;
        ComboBox cmbMode = new ComboBox();
        ComboBox cmbDept = new ComboBox();
        List<string> deptNama = new List<string>();
        DataKelompok kel;
        bool sedangKelompok;

        public HapusMesinForm(HapusMesinKonteks konteks)
        {
            k = konteks;
            izin = Peran.Level >= 5;

            Text = "Hapus user dari mesin";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(780, 580);
            MinimumSize = new Size(680, 500);

            Label judul = new Label();
            judul.Left = 14; judul.Top = 12; judul.Width = 750; judul.Height = 24;
            judul.Font = new Font(Font, FontStyle.Bold);
            judul.Text = "Mesin: " + k.NamaMesin;
            judul.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label peringatan = new Label();
            peringatan.Left = 14; peringatan.Top = 38; peringatan.Width = 750; peringatan.Height = 40;
            peringatan.ForeColor = Color.Firebrick;
            peringatan.Text = "Menghapus user DAN semua sidik jarinya dari mesin ini. Tidak bisa dibatalkan.\r\n"
                + "Admin mesin dan user tanpa cadangan dilewati. Wajah tidak dicadangkan.";
            peringatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            btnTarik.Left = 14; btnTarik.Top = 84; btnTarik.Width = 210; btnTarik.Height = 32;
            btnTarik.Text = "Pull ulang user";
            btnTarik.Enabled = izin;
            btnTarik.Click += delegate { Tarik(); };

            Label lb = new Label();
            lb.Left = 244; lb.Top = 92; lb.Width = 110; lb.Height = 20;
            lb.Text = "Batas per klik:";

            nud.Left = 356; nud.Top = 89; nud.Width = 60;
            nud.Minimum = 1; nud.Maximum = HapusMesinPilih.BatasMaks; nud.Value = HapusMesinPilih.BatasBawaan;
            nud.ValueChanged += delegate { UpdateRingkas(); };

            chkNonaktif.Left = 14; chkNonaktif.Top = 124; chkNonaktif.Width = 300; chkNonaktif.Height = 24;
            chkNonaktif.Text = "Nonaktifkan mesin selama proses";
            chkNonaktif.Checked = true;

            chkTanpa.Left = 330; chkTanpa.Top = 124; chkTanpa.Width = 430; chkTanpa.Height = 24;
            chkTanpa.Text = "Hapus walau belum ada cadangan di master (berisiko)";
            chkTanpa.CheckedChanged += delegate { if (calonTerakhir != null) { Tampilkan(); } };

            btnSemua.Left = 14; btnSemua.Top = 154; btnSemua.Width = 140; btnSemua.Height = 28;
            btnSemua.Text = "Centang semua";
            btnSemua.Click += delegate { CentangSemua(true); };

            btnKosong.Left = 160; btnKosong.Top = 154; btnKosong.Width = 160; btnKosong.Height = 28;
            btnKosong.Text = "Kosongkan centang";
            btnKosong.Click += delegate { CentangSemua(false); };

            Label tips = new Label();
            tips.Left = 332; tips.Top = 160; tips.Width = 430; tips.Height = 20;
            tips.Text = "Shift+Spasi: centang atau lepas semua baris yang disorot.";

            Label lbPilih = new Label();
            lbPilih.Left = 14; lbPilih.Top = 192; lbPilih.Width = 110; lbPilih.Height = 20;
            lbPilih.Text = "Pilih berdasarkan:";
            cmbMode.Left = 128; cmbMode.Top = 188; cmbMode.Width = 180;
            cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMode.Items.AddRange(new object[] { "Manual", "Department", "Masuk pembagian", "Di luar pembagian", "Daftar Hapus" });
            cmbMode.SelectedIndex = 0;
            cmbMode.SelectedIndexChanged += delegate { if (!sedangKelompok) { TerapkanKelompok(); } };
            cmbDept.Left = 318; cmbDept.Top = 188; cmbDept.Width = 446;
            cmbDept.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDept.Enabled = false;
            cmbDept.SelectedIndexChanged += delegate { if (!sedangKelompok) { TerapkanKelompok(); } };
            Controls.Add(lbPilih);
            Controls.Add(cmbMode);
            Controls.Add(cmbDept);

            lv.Left = 14; lv.Top = 220; lv.Width = 750; lv.Height = 266;
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.MultiSelect = true;
            lv.Columns.Add("ID", 90);
            lv.Columns.Add("Nama", 280);
            lv.Columns.Add("Cadangan", 100);
            lv.Columns.Add("Status", 240);
            UrutCentang.Pasang(lv);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lv.ItemChecked += delegate { if (!sedangIsi && !UrutCentang.Sibuk) { UpdateRingkas(); } };
            lv.KeyDown += LvKeyDown;
            // Baris yang dilewati tidak boleh dicentang dengan cara apa pun.
            lv.ItemCheck += delegate (object o, ItemCheckEventArgs e) { if (e.Index < lv.Items.Count && lv.Items[e.Index].Tag != null) { e.NewValue = CheckState.Unchecked; } };

            lblRingkas.Left = 14; lblRingkas.Top = 492; lblRingkas.Width = 750; lblRingkas.Height = 40;
            lblRingkas.Text = izin ? "Klik Pull ulang user untuk memulai." : "Hanya peran administrator yang boleh menghapus user dari mesin.";
            lblRingkas.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            btnHapus.Left = 14; btnHapus.Top = 538; btnHapus.Width = 220; btnHapus.Height = 34;
            btnHapus.Text = "Hapus dari mesin...";
            btnHapus.Enabled = izin;
            btnHapus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnHapus.Click += delegate { Hapus(); };

            btnTutup.Left = 664; btnTutup.Top = 538; btnTutup.Width = 100; btnTutup.Height = 34;
            btnTutup.Text = "Tutup";
            btnTutup.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTutup.Click += delegate { Close(); };

            Controls.Add(judul);
            Controls.Add(peringatan);
            Controls.Add(btnTarik);
            Controls.Add(lb);
            Controls.Add(nud);
            Controls.Add(chkNonaktif);
            Controls.Add(chkTanpa);
            Controls.Add(btnSemua);
            Controls.Add(btnKosong);
            Controls.Add(tips);
            Controls.Add(lv);
            Controls.Add(lblRingkas);
            Controls.Add(btnHapus);
            Controls.Add(btnTutup);
        }

        void Catat(string s) { if (k.Catat != null) { k.Catat(s); } }

        void Info(string teks, bool peringatan)
        {
            MessageBox.Show(this, teks, "Hapus user dari mesin", MessageBoxButtons.OK, peringatan ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void Kosongkan(string pesan)
        {
            calonTerakhir = null;
            idDiMesinTerakhir = null;
            ResetKelompok();
            lv.Items.Clear();
            lblRingkas.Text = pesan;
        }

        HashSet<string> IdTercentang()
        {
            HashSet<string> h = new HashSet<string>();
            foreach (ListViewItem it in lv.Items) { if (it.Checked) { h.Add(it.Text); } }
            return h;
        }

        void LvKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && e.Shift)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                if (lv.SelectedItems.Count == 0) { return; }
                bool target = !lv.SelectedItems[0].Checked;
                sedangIsi = true;
                foreach (ListViewItem it in lv.SelectedItems) { it.Checked = target; }
                sedangIsi = false;
                UpdateRingkas();
            }
        }

        void CentangSemua(bool nilai)
        {
            sedangIsi = true;
            foreach (ListViewItem it in lv.Items) { it.Checked = nilai; }
            sedangIsi = false;
            UpdateRingkas();
        }

        void Tarik()
        {
            if (!izin) { return; }
            Cursor = Cursors.WaitCursor;
            try
            {
                Dictionary<string, string> users = k.TarikUserDiMesin == null ? null : k.TarikUserDiMesin();
                if (users == null)
                {
                    Kosongkan("Gagal membaca user dari mesin. Tidak ada yang diubah.");
                    Info("Gagal membaca user dari mesin. Tidak ada yang diubah.", true);
                    return;
                }
                List<string> semuaId = new List<string>(users.Keys);
                HashSet<string> cad = k.CekCadangan == null ? null : k.CekCadangan(semuaId);
                if (cad == null)
                {
                    Kosongkan("Gagal memeriksa cadangan di database lokal. Tidak ada yang diubah.");
                    Info("Gagal memeriksa cadangan di database lokal. Tidak ada yang diubah.", true);
                    return;
                }
                List<CalonHapus> calon = new List<CalonHapus>();
                foreach (KeyValuePair<string, string> kv in users)
                {
                    CalonHapus c = new CalonHapus();
                    c.Id = kv.Key;
                    c.Nama = kv.Value;
                    c.AdaCadangan = cad.Contains(kv.Key);
                    c.Admin = k.Admin.Contains(kv.Key);
                    calon.Add(c);
                }
                idDiMesinTerakhir = new HashSet<string>(users.Keys);
                calonTerakhir = calon;
                SiapkanKelompok();
                Catat("Tarik ulang user mesin " + k.NamaMesin + ": " + users.Count + " user");
                Tampilkan();
            }
            finally { Cursor = Cursors.Default; }
        }

        int totalLayak;
        string ringkasDilewati = "";

        void Tampilkan()
        {
            if (calonTerakhir == null) { return; }
            HasilPilihHapus p = HapusMesinPilih.Susun(calonTerakhir, idDiMesinTerakhir, HapusMesinPilih.TahapAwalHanyaIdUji,
                chkTanpa.Checked, null, HapusMesinPilih.BatasMaks);
            List<BarisHapus> layak = new List<BarisHapus>(p.Terpilih);
            layak.AddRange(p.Tersisa);
            HashSet<string> tercentang = IdTercentang();

            sedangIsi = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (BarisHapus b in layak)
            {
                ListViewItem it = new ListViewItem(b.Id);
                it.SubItems.Add(b.Nama);
                it.SubItems.Add(b.AdaCadangan ? "ada" : "tidak ada");
                it.SubItems.Add(b.Tanda);
                it.Checked = tercentang.Contains(b.Id);
                lv.Items.Add(it);
            }
            foreach (DilewatiHapus d in p.Dilewati)
            {
                ListViewItem it = new ListViewItem(d.Id);
                it.SubItems.Add(d.Nama);
                it.SubItems.Add("-");
                it.SubItems.Add("dilewati: " + d.Alasan);
                it.ForeColor = Color.Gray;
                it.Tag = d;
                lv.Items.Add(it);
            }
            NomorList.Hitung(lv);
            lv.EndUpdate();
            sedangIsi = false;

            Dictionary<string, int> alasan = new Dictionary<string, int>();
            foreach (DilewatiHapus d in p.Dilewati)
            {
                int n;
                alasan.TryGetValue(d.Alasan, out n);
                alasan[d.Alasan] = n + 1;
            }
            List<string> bagian = new List<string>();
            foreach (KeyValuePair<string, int> kv in alasan) { bagian.Add(kv.Value + " " + kv.Key); }
            totalLayak = layak.Count;
            ringkasDilewati = p.Dilewati.Count == 0 ? "tidak ada" : p.Dilewati.Count + " (" + string.Join("; ", bagian.ToArray()) + ")";
            UpdateRingkas();
        }

        void ResetKelompok()
        {
            sedangKelompok = true;
            kel = null;
            deptNama.Clear();
            cmbDept.Items.Clear();
            cmbDept.Enabled = false;
            cmbMode.SelectedIndex = 0;
            nud.Value = HapusMesinPilih.BatasBawaan;
            sedangKelompok = false;
        }

        void SiapkanKelompok()
        {
            ResetKelompok();
            lv.Items.Clear();
            kel = k.BacaKelompok == null ? null : k.BacaKelompok();
            if (kel == null) { return; }
            sedangKelompok = true;
            foreach (KeyValuePair<string, int> kv in HapusMesinKelompok.DaftarDepartment(idDiMesinTerakhir, kel))
            {
                deptNama.Add(kv.Key);
                cmbDept.Items.Add(kv.Key + "  (" + kv.Value + " di mesin)");
            }
            sedangKelompok = false;
        }

        void TerapkanKelompok()
        {
            if (calonTerakhir == null) { return; }
            int mode = cmbMode.SelectedIndex;
            cmbDept.Enabled = mode == HapusMesinKelompok.Department;
            CentangSemua(false);
            nud.Value = HapusMesinPilih.BatasBawaan;
            if (mode == HapusMesinKelompok.Manual) { return; }
            if (kel == null) { Info("Data department dan pembagian tidak bisa dibaca. Tidak ada yang dicentang.", true); return; }
            string dept = "";
            if (mode == HapusMesinKelompok.Department)
            {
                if (cmbDept.SelectedIndex < 0) { return; }
                dept = deptNama[cmbDept.SelectedIndex];
            }
            else if (mode == HapusMesinKelompok.DariDaftarHapus)
            {
                if (kel.DaftarHapus.Count == 0) { Info("Daftar Hapus untuk mesin ini kosong. Tidak ada yang dicentang.", true); return; }
            }else
            {
                if (kel.Pembagian.Count == 0) { Info("Mesin ini belum punya pembagian. Tidak ada yang dicentang.", true); return; }
                if (mode == HapusMesinKelompok.MasukPembagian)
                {
                    Info("Orang di pembagian SEHARUSNYA ada di mesin ini. Nonaktifkan aturannya dulu, kalau tidak mereka muncul lagi di Perlu ditambah.", true);
                }
            }
            HashSet<string> cocok = HapusMesinKelompok.Pilih(mode, dept, idDiMesinTerakhir, kel);
            int n = 0, sisa = 0;
            sedangIsi = true;
            foreach (ListViewItem it in lv.Items)
            {
                if (it.Tag != null || !cocok.Contains(it.Text)) { continue; }
                if (n < HapusMesinPilih.BatasMaks) { it.Checked = true; n++; }
                else { sisa++; }
            }
            sedangIsi = false;
            UrutCentang.CentangDiAtas(lv);
            if (n > 0) { nud.Value = n; }
            UpdateRingkas();
            if (sisa > 0) { lblRingkas.Text += " Sisa " + sisa + " untuk putaran berikutnya."; }
        }

        string RingkasDept(List<BarisHapus> daftar)
        {
            if (kel == null) { return ""; }
            SortedDictionary<string, int> h = new SortedDictionary<string, int>();
            foreach (BarisHapus b in daftar)
            {
                string dept;
                if (!kel.DeptId.TryGetValue(b.Id, out dept) || dept.Length == 0) { dept = "(tanpa department)"; }
                int n;
                h.TryGetValue(dept, out n);
                h[dept] = n + 1;
            }
            StringBuilder s = new StringBuilder("\r\nPer department:\r\n");
            foreach (KeyValuePair<string, int> kv in h) { s.Append("  ").Append(kv.Key).Append(": ").Append(kv.Value).Append("\r\n"); }
            return s.ToString();
        }

        void UpdateRingkas()
        {
            if (calonTerakhir == null) { return; }
            int centang = 0;
            foreach (ListViewItem it in lv.Items) { if (it.Checked) { centang++; } }
            lblRingkas.Text = "Bisa dihapus: " + totalLayak + ". Dilewati: " + ringkasDilewati + ". Dicentang: " + centang
                + " (batas " + (int)nud.Value + ")" + (centang > (int)nud.Value ? "  <-- melebihi batas" : "") + ".";
        }

        void Hapus()
        {
            if (!izin) { return; }
            if (calonTerakhir == null || idDiMesinTerakhir == null)
            {
                Info("Klik Pull ulang user dulu. Penghapusan tidak boleh memakai data lama.", false);
                return;
            }
            HashSet<string> dicentang = IdTercentang();
            if (dicentang.Count == 0) { Info("Belum ada baris yang dicentang.", false); return; }

            HasilPilihHapus p = HapusMesinPilih.Susun(calonTerakhir, idDiMesinTerakhir, HapusMesinPilih.TahapAwalHanyaIdUji,
                chkTanpa.Checked, dicentang, (int)nud.Value);
            if (p.MelebihiBatas)
            {
                Info("Yang dicentang melebihi batas per klik (" + (int)nud.Value + "). Kurangi centang atau naikkan batas.", true);
                return;
            }
            if (p.Terpilih.Count == 0) { Info("Tidak ada baris yang memenuhi syarat dihapus.", true); return; }

            int tanpa = 0;
            foreach (BarisHapus b in p.Terpilih) { if (!b.AdaCadangan) { tanpa++; } }
            StringBuilder sb = new StringBuilder();
            sb.Append("Mesin: ").Append(k.NamaMesin).Append("\r\n");
            sb.Append("Akan DIHAPUS: ").Append(p.Terpilih.Count).Append(" user beserta sidik jarinya.\r\n");
            if (tanpa > 0) { sb.Append("Tanpa cadangan di master: ").Append(tanpa).Append("  <-- tidak bisa dipulihkan dari aplikasi\r\n"); }
            sb.Append("Nonaktifkan mesin selama proses: ").Append(chkNonaktif.Checked ? "ya" : "tidak").Append("\r\n\r\n");
            int tampil = 0;
            foreach (BarisHapus b in p.Terpilih)
            {
                if (tampil >= 15) { break; }
                sb.Append(b.Id).Append("  ").Append(b.Nama).Append("\r\n");
                tampil++;
            }
            if (p.Terpilih.Count > tampil) { sb.Append("... dan ").Append(p.Terpilih.Count - tampil).Append(" lainnya\r\n"); }
            sb.Append(RingkasDept(p.Terpilih));
            sb.Append("\r\nTindakan ini TIDAK BISA DIBATALKAN. Lanjut?");
            DialogResult r1 = MessageBox.Show(this, sb.ToString(), "Konfirmasi 1 dari 2",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r1 != DialogResult.Yes) { return; }

            string ketik;
            using (KetikNamaMesinHapusDialog dlg = new KetikNamaMesinHapusDialog(k.NamaMesin, p.Terpilih.Count))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                ketik = dlg.Isi;
            }
            if (!HapusMesinPilih.CocokKonfirmasi(ketik, k.NamaMesin))
            {
                Info("Nama mesin yang diketik tidak cocok. Tidak ada yang dihapus.", true);
                return;
            }

            List<string> ids = new List<string>();
            foreach (BarisHapus b in p.Terpilih) { ids.Add(b.Id); }
            Catat("MULAI hapus dari mesin " + k.NamaMesin + ": " + ids.Count + " ID (" + string.Join(",", ids.ToArray())
                + "); nonaktifkan=" + chkNonaktif.Checked + "; tanpaCadangan=" + chkTanpa.Checked);

            HasilHapusBatch hasil;
            Cursor = Cursors.WaitCursor;
            try { hasil = k.Hapus == null ? null : k.Hapus(ids, chkNonaktif.Checked); }
            finally { Cursor = Cursors.Default; }

            if (hasil == null) { Info("Penghapusan tidak dapat dijalankan.", true); return; }
            if (hasil.Galat.Length > 0)
            {
                Catat("Hapus ditolak: " + hasil.Galat);
                Info(hasil.Galat + "\r\nTidak ada yang dihapus.", true);
                return;
            }

            int sukses = 0, belumVerif = 0, gagal = 0;
            StringBuilder det = new StringBuilder();
            int baris = 0;
            foreach (HasilHapusUser h in hasil.Hasil)
            {
                Catat(h.Id + ": " + (h.Sukses ? "TERHAPUS (terverifikasi)" : "TIDAK SUKSES - " + h.Pesan));
                if (h.Sukses) { sukses++; continue; }
                if (h.Dihapus) { belumVerif++; } else { gagal++; }
                if (baris < 15) { det.Append(h.Id).Append(": ").Append(h.Pesan).Append("\r\n"); baris++; }
            }
            int tidakDiproses = ids.Count - hasil.Hasil.Count;
            string ringkas = "Selesai. Terhapus dan terverifikasi: " + sukses + ", dihapus tetapi belum terverifikasi: " + belumVerif
                + ", gagal: " + gagal + ", tidak diproses (berhenti di galat): " + tidakDiproses + ".";
            Catat("SELESAI hapus dari mesin " + k.NamaMesin + ": " + ringkas);
            Kosongkan("Selesai. Klik Pull ulang user untuk melihat keadaan terbaru.");
            Info(ringkas + (det.Length > 0 ? "\r\n\r\n" + det.ToString() : ""), gagal + belumVerif + tidakDiproses > 0);
        }
    }
}
