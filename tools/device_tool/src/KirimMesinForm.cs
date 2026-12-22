using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Pekerjaan nyata (menarik mesin, menghitung rencana, membuka jari, menulis) diberikan lewat delegasi,
    // sehingga layar ini hanya mengurus tampilan, batas, dan konfirmasi.
    public class KirimMesinKonteks
    {
        public string NamaMesin = "";
        public Func<HashSet<string>> TarikIdDiMesin;
        public Func<HashSet<string>, List<CalonKirim>> HitungCalon;
        public Func<List<string>, HasilBacaJari> BacaJari;
        public Func<List<BarisKirim>, Dictionary<string, List<JariKirim>>, List<HasilTulisUser>> Kirim;
        public Func<Dictionary<string, int>> HitungKonflik;
        public Action<string> Catat;
    }

    public class KetikNamaMesinDialog : Form
    {
        TextBox tb = new TextBox();
        public string Isi { get { return tb.Text; } }

        public KetikNamaMesinDialog(string namaMesin)
        {
            Text = "Konfirmasi kedua";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 150);

            Label l = new Label();
            l.Left = 14; l.Top = 14; l.Width = 392; l.Height = 48;
            l.Text = "Ketik nama mesin tujuan untuk melanjutkan:" + Environment.NewLine + namaMesin;

            tb.Left = 14; tb.Top = 68; tb.Width = 392;

            Button ok = new Button();
            ok.Text = "Lanjut"; ok.Left = 226; ok.Top = 104; ok.Width = 88; ok.Height = 30;
            ok.DialogResult = DialogResult.OK;

            Button batal = new Button();
            batal.Text = "Batal"; batal.Left = 318; batal.Top = 104; batal.Width = 88; batal.Height = 30;
            batal.DialogResult = DialogResult.Cancel;

            Controls.Add(l);
            Controls.Add(tb);
            Controls.Add(ok);
            Controls.Add(batal);
            AcceptButton = ok;
            CancelButton = batal;
        }
    }

    public class KirimMesinForm : Form
    {
        readonly KirimMesinKonteks k;
        readonly bool izin;
        CheckBox chkJari = new CheckBox();
        NumericUpDown nud = new NumericUpDown();
        Button btnHitung = new Button();
        Button btnKirim = new Button();
        Button btnTutup = new Button();
        ListView lv = new ListView();
        Label lblRingkas = new Label();

        List<CalonKirim> calonTerakhir;
        HashSet<string> idDiMesinTerakhir;
        Dictionary<string, int> amanTerakhir = new Dictionary<string, int>();
        Dictionary<string, int> konflikTerakhir;
        HasilBacaJari bacaTerakhir;
        bool sedangHitung;

        public KirimMesinForm(KirimMesinKonteks konteks)
        {
            k = konteks;
            izin = Peran.Level >= Brankas.LevelMinimal;

            Text = "Kirim user ke mesin";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 540);
            MinimumSize = new Size(640, 460);

            Label judul = new Label();
            judul.Left = 14; judul.Top = 12; judul.Width = 730; judul.Height = 24;
            judul.Font = new Font(Font, FontStyle.Bold);
            judul.Text = "Mesin tujuan: " + k.NamaMesin;
            judul.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label catatan = new Label();
            catatan.Left = 14; catatan.Top = 38; catatan.Width = 730; catatan.Height = 20;
            catatan.Text = "Hanya menambah user baru. Tidak menghapus dan tidak menimpa apa pun di mesin.";
            catatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            chkJari.Left = 14; chkJari.Top = 66; chkJari.Width = 190; chkJari.Height = 24;
            chkJari.Text = "Sertakan sidik jari";
            chkJari.Checked = true;
            chkJari.CheckedChanged += delegate { if (!sedangHitung) { Kosongkan("Pengaturan berubah. Klik Tarik ulang dan hitung."); } };

            Label lb = new Label();
            lb.Left = 220; lb.Top = 70; lb.Width = 110; lb.Height = 20;
            lb.Text = "Batas per klik:";

            nud.Left = 332; nud.Top = 67; nud.Width = 60;
            nud.Minimum = 1; nud.Maximum = 100; nud.Value = KirimMesinPilih.BatasBawaan;
            nud.ValueChanged += delegate { if (calonTerakhir != null) { Tampilkan(); } };

            btnHitung.Left = 420; btnHitung.Top = 62; btnHitung.Width = 200; btnHitung.Height = 32;
            btnHitung.Text = "Tarik ulang dan hitung";
            btnHitung.Click += delegate { Hitung(); };

            lv.Left = 14; lv.Top = 104; lv.Width = 730; lv.Height = 340;
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.Columns.Add("ID", 90);
            lv.Columns.Add("Nama", 300);
            lv.Columns.Add("Jari", 300);
            UrutCentang.Pasang(lv);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            lblRingkas.Left = 14; lblRingkas.Top = 452; lblRingkas.Width = 730; lblRingkas.Height = 36;
            lblRingkas.Text = izin ? "Klik Tarik ulang dan hitung untuk memulai." : "Hanya peran manager ke atas yang boleh mengirim user ke mesin.";
            lblRingkas.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            btnKirim.Left = 14; btnKirim.Top = 494; btnKirim.Width = 200; btnKirim.Height = 34;
            btnKirim.Text = "Kirim ke mesin...";
            btnKirim.Enabled = izin;
            btnKirim.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnKirim.Click += delegate { Kirim(); };

            btnTutup.Left = 644; btnTutup.Top = 494; btnTutup.Width = 100; btnTutup.Height = 34;
            btnTutup.Text = "Tutup";
            btnTutup.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTutup.Click += delegate { Close(); };

            btnHitung.Enabled = izin;

            Controls.Add(judul);
            Controls.Add(catatan);
            Controls.Add(chkJari);
            Controls.Add(lb);
            Controls.Add(nud);
            Controls.Add(btnHitung);
            Controls.Add(lv);
            Controls.Add(lblRingkas);
            Controls.Add(btnKirim);
            Controls.Add(btnTutup);
        }

        void Catat(string s)
        {
            if (k.Catat != null) { k.Catat(s); }
        }

        void Info(string teks, bool peringatan)
        {
            MessageBox.Show(this, teks, "Kirim user ke mesin", MessageBoxButtons.OK, peringatan ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void Kosongkan(string pesan)
        {
            calonTerakhir = null;
            lv.Items.Clear();
            lblRingkas.Text = pesan;
        }

        void Hitung()
        {
            if (!izin) { return; }
            sedangHitung = true;
            Cursor = Cursors.WaitCursor;
            try
            {
                HashSet<string> idDi = k.TarikIdDiMesin == null ? null : k.TarikIdDiMesin();
                if (idDi == null)
                {
                    Kosongkan("Gagal membaca user dari mesin. Tidak ada yang diubah.");
                    Info("Gagal membaca user dari mesin. Tidak ada yang diubah.", true);
                    return;
                }

                List<CalonKirim> calon = k.HitungCalon == null ? new List<CalonKirim>() : k.HitungCalon(idDi);
                Dictionary<string, int> aman = new Dictionary<string, int>();
                HasilBacaJari baca = null;

                if (chkJari.Checked && k.BacaJari != null)
                {
                    List<string> ids = new List<string>();
                    foreach (CalonKirim c in calon) { ids.Add(c.Id); }
                    baca = k.BacaJari(ids);
                    if (baca == null)
                    {
                        chkJari.Checked = false;
                        Info("Master jari tidak dapat dibuka (periksa peran atau sesi masuk). Jari tidak disertakan.", true);
                    }
                    else
                    {
                        foreach (KeyValuePair<string, List<JariKirim>> kv in baca.PerId) { aman[kv.Key] = kv.Value.Count; }
                    }
                }

                idDiMesinTerakhir = idDi;
                calonTerakhir = calon;
                amanTerakhir = aman;
                bacaTerakhir = baca;
                konflikTerakhir = k.HitungKonflik == null ? null : k.HitungKonflik();
                Tampilkan();
            }
            catch (Exception ex)
            {
                Kosongkan("Galat: " + ex.Message);
                Info("Galat: " + ex.Message, true);
            }
            finally
            {
                Cursor = Cursors.Default;
                sedangHitung = false;
            }
        }

        void Tampilkan()
        {
            HasilPilihKirim h = KirimMesinPilih.Susun(calonTerakhir, idDiMesinTerakhir, amanTerakhir, konflikTerakhir,
                chkJari.Checked, null, (int)nud.Value);
            lv.Items.Clear();
            foreach (BarisKirim b in h.Terpilih)
            {
                ListViewItem it = new ListViewItem(b.Id);
                it.SubItems.Add(b.Nama);
                it.SubItems.Add(b.Tanda + " (" + b.JariAman + " jari)");
                it.Checked = !(chkJari.Checked && (b.Tanda == KirimMesinPilih.TandaTanpaJari || b.Tanda == KirimMesinPilih.TandaKonflik));
                it.Tag = b;
                lv.Items.Add(it);
            }
            NomorList.Hitung(lv);
            lblRingkas.Text = string.Format("Siap dikirim: {0} user (batas {1}). Tersisa untuk klik berikutnya: {2}. Dilewati: {3}.",
                lv.CheckedItems.Count, h.Batas, h.Tersisa.Count, h.Dilewati.Count);
            int takDicentang = h.Terpilih.Count - lv.CheckedItems.Count;
            if (takDicentang > 0) { lblRingkas.Text += " " + takDicentang + " user tanpa jari atau dengan jari konflik tidak dicentang otomatis."; }
        }

        void Kirim()
        {
            if (!izin) { return; }
            if (calonTerakhir == null) { Info("Klik Tarik ulang dan hitung dulu.", false); return; }

            HashSet<string> dicentang = new HashSet<string>();
            foreach (ListViewItem it in lv.CheckedItems)
            {
                BarisKirim b = (BarisKirim)it.Tag;
                dicentang.Add(b.Id);
            }
            if (dicentang.Count == 0) { Info("Belum ada user yang dicentang.", false); return; }

            HasilPilihKirim v = KirimMesinPilih.Susun(calonTerakhir, idDiMesinTerakhir, amanTerakhir, konflikTerakhir,
                chkJari.Checked, dicentang, (int)nud.Value);
            if (v.MelebihiBatas)
            {
                Info("Jumlah yang dicentang melebihi batas " + v.Batas + ". Kurangi centang atau naikkan batas. Tidak ada yang dikirim.", true);
                return;
            }
            if (v.Terpilih.Count == 0) { Info("Tidak ada user yang layak dikirim.", false); return; }

            int siap = 0, tanpa = 0, konf = 0;
            foreach (BarisKirim b in v.Terpilih)
            {
                if (b.Tanda == KirimMesinPilih.TandaSiap) { siap++; }
                else if (b.Tanda == KirimMesinPilih.TandaTanpaJari) { tanpa++; }
                else if (b.Tanda == KirimMesinPilih.TandaKonflik) { konf++; }
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Kirim " + v.Terpilih.Count + " user ke mesin: " + k.NamaMesin + "?");
            sb.AppendLine();
            if (chkJari.Checked) { sb.AppendLine("Dengan jari: " + siap + ", tanpa jari: " + tanpa + ", jari konflik dilewati: " + konf + "."); }
            else { sb.AppendLine("Jari tidak disertakan."); }
            sb.AppendLine();
            if (chkJari.Checked && (tanpa > 0 || konf > 0)) { sb.AppendLine("PERHATIAN: user tanpa jari lengkap tidak bisa ditambah jari belakangan, karena user yang sudah ada tidak ditimpa."); sb.AppendLine(); }
            sb.AppendLine("Contoh:");
            for (int i = 0; i < v.Terpilih.Count && i < 5; i++) { sb.AppendLine("  " + v.Terpilih[i].Id + "  " + v.Terpilih[i].Nama); }
            sb.AppendLine();
            sb.AppendLine("Hanya menambah user baru. Tidak ada yang dihapus atau ditimpa.");

            DialogResult r1 = MessageBox.Show(this, sb.ToString(), "Konfirmasi pertama", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r1 != DialogResult.Yes) { return; }

            using (KetikNamaMesinDialog dlg = new KetikNamaMesinDialog(k.NamaMesin))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                if (!KirimMesinPilih.CocokKonfirmasi(dlg.Isi, k.NamaMesin))
                {
                    Info("Nama mesin tidak cocok. Tidak ada yang dikirim.", true);
                    return;
                }
            }

            Dictionary<string, List<JariKirim>> jari = null;
            if (chkJari.Checked && bacaTerakhir != null) { jari = bacaTerakhir.PerId; }

            List<HasilTulisUser> hasil;
            Cursor = Cursors.WaitCursor;
            try
            {
                Catat("Kirim ke mesin " + k.NamaMesin + ": mulai, " + v.Terpilih.Count + " user");
                hasil = k.Kirim == null ? new List<HasilTulisUser>() : k.Kirim(v.Terpilih, jari);
            }
            finally { Cursor = Cursors.Default; }

            int sukses = 0, dilewati = 0, gagalN = 0;
            StringBuilder masalah = new StringBuilder();
            foreach (HasilTulisUser h in hasil)
            {
                if (h.Sukses) { sukses++; }
                else if (h.Dilewati) { dilewati++; }
                else
                {
                    gagalN++;
                    if (gagalN <= 10) { masalah.AppendLine(h.Id + ": " + h.Pesan); }
                }
                Catat("user " + h.Id + ": " + (h.Sukses ? "ok" : h.Pesan));
            }
            Catat("Kirim ke mesin " + k.NamaMesin + ": " + hasil.Count + " diproses, " + sukses + " sukses, " + dilewati + " dilewati, " + gagalN + " gagal");

            StringBuilder ringkas = new StringBuilder();
            ringkas.AppendLine("Selesai. Sukses: " + sukses + ", dilewati (sudah ada): " + dilewati + ", gagal atau tidak diproses: " + gagalN + ".");
            if (masalah.Length > 0) { ringkas.AppendLine(); ringkas.Append(masalah.ToString()); }
            Info(ringkas.ToString(), gagalN > 0);

            Hitung();
        }
    }
}