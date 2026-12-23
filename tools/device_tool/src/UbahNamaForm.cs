using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class HasilUbahBatch
    {
        public string Galat = "";
        public List<HasilUbahNama> Hasil = new List<HasilUbahNama>();
    }

    public class UbahNamaKonteks
    {
        public string NamaMesin = "";
        // id -> nama untuk semua user di mesin (tarik langsung). null bila gagal.
        public Func<Dictionary<string, string>> TarikUserDiMesin;
        // id -> nama master, hanya master berstatus dikonfirmasi. null bila gagal.
        public Func<Dictionary<string, string>> BacaMaster;
        // parameter: daftar [id, namaBaru], nonaktifkan mesin. Sudah termasuk verifikasi sambungan baru.
        public Func<List<string[]>, bool, HasilUbahBatch> Ubah;
        public Action<string> Catat;
    }

    public class KetikNamaMesinUbahDialog : Form
    {
        TextBox tb = new TextBox();
        public string Isi { get { return tb.Text; } }

        public KetikNamaMesinUbahDialog(string namaMesin, int jumlah)
        {
            Text = "Konfirmasi 2 dari 2";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(430, 160);

            Label l = new Label();
            l.Left = 14; l.Top = 12; l.Width = 402; l.Height = 64;
            l.Text = "Anda akan MENGUBAH NAMA " + jumlah + " user di mesin " + namaMesin
                + ". Privilege dan sidik jari tidak diubah.\r\nKetik nama mesin persis untuk melanjutkan:";
            tb.Left = 14; tb.Top = 84; tb.Width = 402;

            Button ok = new Button();
            ok.Text = "Ubah";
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
            CancelButton = batal;   // sengaja tanpa AcceptButton
            ActiveControl = tb;
        }
    }

    // K3 tahap 3: layar perbarui nama user yang sudah ada di SATU mesin. Administrator saja.
    public class UbahNamaForm : Form
    {
        readonly UbahNamaKonteks k;
        readonly bool izin;
        CheckBox chkNonaktif = new CheckBox();
        NumericUpDown nud = new NumericUpDown();
        Button btnTarik = new Button();
        Button btnSemua = new Button();
        Button btnKosong = new Button();
        Button btnUbah = new Button();
        Button btnTutup = new Button();
        ListView lv = new ListView();
        Label lblRingkas = new Label();

        List<CalonUbahNama> calonTerakhir;
        HashSet<string> idDiMesinTerakhir;
        bool sedangIsi;
        int totalLayak;
        string ringkasDilewati = "";

        public UbahNamaForm(UbahNamaKonteks konteks)
        {
            k = konteks;
            izin = Peran.Level >= 5;

            Text = "Perbarui nama di mesin";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(780, 580);
            MinimumSize = new Size(680, 500);

            Label judul = new Label();
            judul.Left = 14; judul.Top = 12; judul.Width = 750; judul.Height = 24;
            judul.Font = new Font(Font, FontStyle.Bold);
            judul.Text = "Mesin: " + k.NamaMesin;
            judul.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label info = new Label();
            info.Left = 14; info.Top = 38; info.Width = 750; info.Height = 40;
            info.ForeColor = Color.FromArgb(160, 60, 0);
            info.Text = "Mengubah NAMA user yang sudah ada agar sama dengan master (dikonfirmasi). Privilege, password, dan sidik jari tidak diubah.\r\n"
                + "Nama lebih dari " + UbahNamaPilih.MaksNamaMesin + " huruf dilewati (perpendek lewat Master user > Ubah nama).";
            info.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            btnTarik.Left = 14; btnTarik.Top = 84; btnTarik.Width = 210; btnTarik.Height = 32;
            btnTarik.Text = "Ambil ulang user mesin";
            btnTarik.Enabled = izin;
            btnTarik.Click += delegate { Tarik(); };

            Label lb = new Label();
            lb.Left = 244; lb.Top = 92; lb.Width = 110; lb.Height = 20;
            lb.Text = "Batas per klik:";

            nud.Left = 356; nud.Top = 89; nud.Width = 60;
            nud.Minimum = 1; nud.Maximum = UbahNamaPilih.BatasMaks; nud.Value = UbahNamaPilih.BatasBawaan;
            nud.ValueChanged += delegate { UpdateRingkas(); };

            chkNonaktif.Left = 14; chkNonaktif.Top = 124; chkNonaktif.Width = 300; chkNonaktif.Height = 24;
            chkNonaktif.Text = "Nonaktifkan mesin selama proses";
            chkNonaktif.Checked = true;

            btnSemua.Left = 14; btnSemua.Top = 154; btnSemua.Width = 140; btnSemua.Height = 28;
            btnSemua.Text = "Centang semua";
            btnSemua.Click += delegate { CentangSemua(true); };

            btnKosong.Left = 160; btnKosong.Top = 154; btnKosong.Width = 160; btnKosong.Height = 28;
            btnKosong.Text = "Kosongkan centang";
            btnKosong.Click += delegate { CentangSemua(false); };

            Label tips = new Label();
            tips.Left = 332; tips.Top = 160; tips.Width = 430; tips.Height = 20;
            tips.Text = "Shift+Spasi: centang atau lepas semua baris yang disorot.";

            lv.Left = 14; lv.Top = 190; lv.Width = 750; lv.Height = 296;
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.MultiSelect = true;
            lv.Columns.Add("ID", 80);
            lv.Columns.Add("Nama di mesin", 280);
            lv.Columns.Add("Nama master (baru)", 280);
            lv.Columns.Add("Huruf", 60);
            UrutCentang.Pasang(lv);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lv.ItemChecked += delegate { if (!sedangIsi && !UrutCentang.Sibuk) { UpdateRingkas(); } };
            lv.KeyDown += LvKeyDown;

            lblRingkas.Left = 14; lblRingkas.Top = 492; lblRingkas.Width = 750; lblRingkas.Height = 40;
            lblRingkas.Text = izin ? "Klik Ambil ulang user mesin untuk memulai." : "Hanya peran administrator yang boleh mengubah nama user di mesin.";
            lblRingkas.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            btnUbah.Left = 14; btnUbah.Top = 538; btnUbah.Width = 220; btnUbah.Height = 34;
            btnUbah.Text = "Perbarui nama di mesin...";
            btnUbah.Enabled = izin;
            btnUbah.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnUbah.Click += delegate { Ubah(); };

            btnTutup.Left = 664; btnTutup.Top = 538; btnTutup.Width = 100; btnTutup.Height = 34;
            btnTutup.Text = "Tutup";
            btnTutup.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTutup.Click += delegate { Close(); };

            Controls.Add(judul);
            Controls.Add(info);
            Controls.Add(btnTarik);
            Controls.Add(lb);
            Controls.Add(nud);
            Controls.Add(chkNonaktif);
            Controls.Add(btnSemua);
            Controls.Add(btnKosong);
            Controls.Add(tips);
            Controls.Add(lv);
            Controls.Add(lblRingkas);
            Controls.Add(btnUbah);
            Controls.Add(btnTutup);
        }

        void Catat(string s) { if (k.Catat != null) { k.Catat(s); } }

        void Info(string teks, bool peringatan)
        {
            MessageBox.Show(this, teks, "Perbarui nama di mesin", MessageBoxButtons.OK, peringatan ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void Kosongkan(string pesan)
        {
            calonTerakhir = null;
            idDiMesinTerakhir = null;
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
                Dictionary<string, string> master = k.BacaMaster == null ? null : k.BacaMaster();
                if (master == null)
                {
                    Kosongkan("Gagal membaca master di database lokal. Tidak ada yang diubah.");
                    Info("Gagal membaca master di database lokal. Tidak ada yang diubah.", true);
                    return;
                }
                List<CalonUbahNama> calon = new List<CalonUbahNama>();
                foreach (KeyValuePair<string, string> kv in users)
                {
                    string nm;
                    if (!master.TryGetValue(kv.Key, out nm)) { continue; }
                    CalonUbahNama c = new CalonUbahNama();
                    c.Id = kv.Key;
                    c.NamaMesin = kv.Value;
                    c.NamaMaster = nm;
                    calon.Add(c);
                }
                idDiMesinTerakhir = new HashSet<string>(users.Keys);
                calonTerakhir = calon;
                Catat("Ambil ulang user mesin " + k.NamaMesin + ": " + users.Count + " user, " + calon.Count + " punya master dikonfirmasi");
                Tampilkan();
            }
            finally { Cursor = Cursors.Default; }
        }

        void Tampilkan()
        {
            if (calonTerakhir == null) { return; }
            HasilPilihUbahNama p = UbahNamaPilih.Susun(calonTerakhir, idDiMesinTerakhir, null, UbahNamaPilih.BatasMaks);
            List<BarisUbahNama> layak = new List<BarisUbahNama>(p.Terpilih);
            layak.AddRange(p.Tersisa);
            HashSet<string> tercentang = IdTercentang();

            sedangIsi = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (BarisUbahNama b in layak)
            {
                ListViewItem it = new ListViewItem(b.Id);
                it.SubItems.Add(b.NamaMesin);
                it.SubItems.Add(b.NamaBaru);
                it.SubItems.Add(b.NamaBaru.Length.ToString());
                it.Checked = tercentang.Contains(b.Id);
                lv.Items.Add(it);
            }
            NomorList.Hitung(lv);
            lv.EndUpdate();
            sedangIsi = false;

            Dictionary<string, int> alasan = new Dictionary<string, int>();
            foreach (DilewatiUbahNama d in p.Dilewati)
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

        void UpdateRingkas()
        {
            if (calonTerakhir == null) { return; }
            int centang = 0;
            foreach (ListViewItem it in lv.Items) { if (it.Checked) { centang++; } }
            lblRingkas.Text = "Bisa diubah: " + totalLayak + ". Dilewati: " + ringkasDilewati + ". Dicentang: " + centang
                + " (batas " + (int)nud.Value + ")" + (centang > (int)nud.Value ? "  <-- melebihi batas" : "") + ".";
        }

        void Ubah()
        {
            if (!izin) { return; }
            if (calonTerakhir == null || idDiMesinTerakhir == null)
            {
                Info("Klik Ambil ulang user mesin dulu. Perubahan tidak boleh memakai data lama.", false);
                return;
            }
            HashSet<string> dicentang = IdTercentang();
            if (dicentang.Count == 0) { Info("Belum ada baris yang dicentang.", false); return; }

            HasilPilihUbahNama p = UbahNamaPilih.Susun(calonTerakhir, idDiMesinTerakhir, dicentang, (int)nud.Value);
            if (p.MelebihiBatas)
            {
                Info("Yang dicentang melebihi batas per klik (" + (int)nud.Value + "). Kurangi centang atau naikkan batas.", true);
                return;
            }
            if (p.Terpilih.Count == 0) { Info("Tidak ada baris yang memenuhi syarat.", true); return; }

            StringBuilder sb = new StringBuilder();
            sb.Append("Mesin: ").Append(k.NamaMesin).Append("\r\n");
            sb.Append("Akan DIUBAH NAMANYA: ").Append(p.Terpilih.Count).Append(" user. Privilege dan sidik jari tidak diubah.\r\n");
            sb.Append("Nonaktifkan mesin selama proses: ").Append(chkNonaktif.Checked ? "ya" : "tidak").Append("\r\n\r\n");
            int tampil = 0;
            foreach (BarisUbahNama b in p.Terpilih)
            {
                if (tampil >= 15) { break; }
                sb.Append(b.Id).Append("  [").Append(b.NamaMesin).Append("]  ->  [").Append(b.NamaBaru).Append("]\r\n");
                tampil++;
            }
            if (p.Terpilih.Count > tampil) { sb.Append("... dan ").Append(p.Terpilih.Count - tampil).Append(" lainnya\r\n"); }
            sb.Append("\r\nLanjut?");
            DialogResult r1 = MessageBox.Show(this, sb.ToString(), "Konfirmasi 1 dari 2",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r1 != DialogResult.Yes) { return; }

            string ketik;
            using (KetikNamaMesinUbahDialog dlg = new KetikNamaMesinUbahDialog(k.NamaMesin, p.Terpilih.Count))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                ketik = dlg.Isi;
            }
            if (!KirimMesinPilih.CocokKonfirmasi(ketik, k.NamaMesin))
            {
                Info("Nama mesin yang diketik tidak cocok. Tidak ada yang diubah.", true);
                return;
            }

            List<string[]> daftar = new List<string[]>();
            foreach (BarisUbahNama b in p.Terpilih) { daftar.Add(new string[] { b.Id, b.NamaBaru }); }
            Catat("MULAI perbarui nama di mesin " + k.NamaMesin + ": " + daftar.Count + " ID; nonaktifkan=" + chkNonaktif.Checked);

            HasilUbahBatch hasil;
            Cursor = Cursors.WaitCursor;
            try { hasil = k.Ubah == null ? null : k.Ubah(daftar, chkNonaktif.Checked); }
            finally { Cursor = Cursors.Default; }

            if (hasil == null) { Info("Perubahan tidak dapat dijalankan.", true); return; }
            if (hasil.Galat.Length > 0)
            {
                Catat("Perubahan ditolak: " + hasil.Galat);
                Info(hasil.Galat + "\r\nTidak ada yang diubah.", true);
                return;
            }

            int sukses = 0, belumVerif = 0, gagal = 0;
            StringBuilder det = new StringBuilder();
            int baris = 0;
            foreach (HasilUbahNama h in hasil.Hasil)
            {
                Catat(h.Id + ": " + (h.Sukses ? "NAMA DIPERBARUI (terverifikasi)" : "TIDAK SUKSES - " + h.Pesan));
                if (h.Sukses) { sukses++; continue; }
                if (h.Ditulis) { belumVerif++; } else { gagal++; }
                if (baris < 15) { det.Append(h.Id).Append(": ").Append(h.Pesan).Append("\r\n"); baris++; }
            }
            int tidakDiproses = daftar.Count - hasil.Hasil.Count;
            foreach (HasilUbahNama h in hasil.Hasil) { if (!h.Ditulis && h.Pesan.Length == 0) { tidakDiproses++; } }
            string ringkas = "Selesai. Diperbarui dan terverifikasi: " + sukses + ", ditulis tetapi belum terverifikasi: " + belumVerif
                + ", gagal atau tidak diproses: " + (gagal) + ".";
            Catat("SELESAI perbarui nama di mesin " + k.NamaMesin + ": " + ringkas);
            Kosongkan("Selesai. Ambil ulang user mesin untuk melihat keadaan terbaru, lalu perbarui snapshot lewat menu Karyawan.");
            Info(ringkas + (det.Length > 0 ? "\r\n\r\n" + det.ToString() : "")
                + "\r\n\r\nSnapshot di database belum berubah. Jalankan Karyawan > Ambil user dari mesin.", gagal + belumVerif > 0);
        }
    }
}