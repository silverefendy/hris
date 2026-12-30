using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Menyalin jari antar ID di database. Mesin tidak disentuh.
    public class SalinJariForm : Form
    {
        static readonly string[] Nama = { "Kelingking", "Jari manis", "Jari tengah", "Telunjuk", "Jempol",
            "Jempol", "Telunjuk", "Jari tengah", "Jari manis", "Kelingking" };
        TextBox txtDari = new TextBox(), txtKe = new TextBox();
        Label lblDari = new Label(), lblKe = new Label();
        CheckBox[] cek = new CheckBox[10];
        Button btnSalin = new Button(), btnHapus = new Button();
        string namaDari, namaKe;

        public SalinJariForm()
        {
            Text = "Salin sidik jari";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 390);
            Tulisan("1. ID asal", 14, 16, 130);
            Tulisan("2. Salin ke ID", 14, 50, 130);
            txtDari.SetBounds(150, 14, 90, 24); txtKe.SetBounds(150, 48, 90, 24);
            lblDari.SetBounds(250, 16, 260, 22); lblKe.SetBounds(250, 50, 260, 22);
            lblDari.UseMnemonic = false; lblKe.UseMnemonic = false;
            Controls.AddRange(new Control[] { txtDari, txtKe, lblDari, lblKe });
            Tulisan("3. Centang jari. Mau hapus saja? Nomor 2 boleh kosong.", 14, 90, 480);
            Tulisan("Tangan kiri", 14, 118, 200);
            Tulisan("Tangan kanan", 270, 118, 200);
            for (int i = 0; i < 10; i++)
            {
                cek[i] = new CheckBox();
                cek[i].SetBounds(i < 5 ? 14 : 270, 144 + (i < 5 ? 4 - i : i - 5) * 30, 240, 24);
                cek[i].CheckedChanged += delegate { Tombol(); };
                Controls.Add(cek[i]);
            }
            btnSalin.Text = "Salin jari"; btnSalin.SetBounds(14, 340, 160, 34);
            btnSalin.Click += delegate { Salin(); };
            Button tutup = new Button();
            tutup.Text = "Tutup"; tutup.SetBounds(406, 340, 100, 34);
            tutup.DialogResult = DialogResult.Cancel;
            CancelButton = tutup;
            btnHapus.Text = "Hapus jari dari ID asal"; btnHapus.SetBounds(190, 340, 200, 34); btnHapus.Click += delegate { HapusDicentang(); }; Controls.Add(btnHapus); Controls.Add(btnSalin); Controls.Add(tutup);
            txtDari.TextChanged += delegate { Muat(); };
            txtKe.TextChanged += delegate { Muat(); };
            Shown += delegate { Muat(); };
        }

        void Tulisan(string teks, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = teks; l.SetBounds(x, y, w, 22);
            Controls.Add(l);
        }

        static string CariNama(SQLiteConnection c, string id)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT IFNULL(nama_mesin, '') FROM user_master WHERE id_mesin = @i", c))
            {
                cmd.Parameters.AddWithValue("@i", id);
                object o = cmd.ExecuteScalar();
                return o == null ? null : Convert.ToString(o);
            }
        }

        static Dictionary<int, string> Jari(SQLiteConnection c, string id)
        {
            Dictionary<int, string> h = new Dictionary<int, string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT jari, hash FROM template_master WHERE id_mesin = @i", c))
            {
                cmd.Parameters.AddWithValue("@i", id);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) { h[Convert.ToInt32(r.GetValue(0))] = Convert.ToString(r.GetValue(1)); }
                }
            }
            return h;
        }

        void Muat()
        {
            try
            {
                string dari = txtDari.Text.Trim(), ke = txtKe.Text.Trim();
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    namaDari = CariNama(c, dari); namaKe = CariNama(c, ke);
                    Dictionary<int, string> a = Jari(c, dari), b = Jari(c, ke);
                    lblDari.Text = dari.Length == 0 ? "" : (namaDari == null ? "ID tidak ditemukan" : namaDari + " (" + a.Count + " jari)");
                    lblKe.Text = ke.Length == 0 ? "" : (namaKe == null ? "ID tidak ditemukan" : namaKe + " (" + b.Count + " jari)");
                    for (int f = 0; f < 10; f++)
                    {
                        bool ada = a.ContainsKey(f) && namaKe != null && dari != ke;
                        bool sama = ada && b.ContainsKey(f) && b[f] == a[f];
                        cek[f].Checked = false;
                        cek[f].Enabled = a.ContainsKey(f);
                        cek[f].Text = Nama[f] + (!a.ContainsKey(f) ? " (tidak ada)" : sama ? " (sudah sama)" : ada && b.ContainsKey(f) ? " (akan mengganti)" : "");
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal membaca: " + ex.Message, Text); }
            Tombol();
        }

        void Tombol()
        {
            bool ada = false;
            foreach (CheckBox c in cek) { if (c != null && c.Checked) { ada = true; } }
            btnSalin.Enabled = ada && namaKe != null && txtDari.Text.Trim() != txtKe.Text.Trim(); btnHapus.Enabled = ada;
        }

        void HapusDicentang()
        {
            string id = txtDari.Text.Trim();
            List<int> pilih = new List<int>();
            string daftar = "";
            for (int f = 0; f < 10; f++)
            {
                if (cek[f].Checked) { pilih.Add(f); daftar += "\r\n- " + Nama[f] + (f < 5 ? " kiri" : " kanan"); }
            }
            if (MessageBox.Show(this, "Hapus jari berikut dari " + id + " " + namaDari + " di database?" + daftar + "\r\n\r\nMesin tidak berubah.", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            Hapus(id, pilih);
        }

        void Hapus(string id, List<int> pilih)
        {
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                {
                    if (Brankas.Buka(c) == null) { return; }
                    HdtDatabase.Cadangkan(c, Path.Combine(Path.GetDirectoryName(berkas), "hdt_sebelum_hapus_jari_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".sqlite"));
                    using (SQLiteTransaction t = c.BeginTransaction())
                    {
                        foreach (int f in pilih)
                        {
                            using (SQLiteCommand cmd = new SQLiteCommand(
                                "DELETE FROM template_master WHERE id_mesin = @i AND jari = @j; " +
                                "INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @r, @i, 'template_master', @l, '', 'hapus jari')", c, t))
                            {
                                cmd.Parameters.AddWithValue("@i", id); cmd.Parameters.AddWithValue("@j", f);
                                cmd.Parameters.AddWithValue("@w", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                                cmd.Parameters.AddWithValue("@u", Environment.UserName + "@" + Environment.MachineName);
                                cmd.Parameters.AddWithValue("@r", Peran.NamaAktif);
                                cmd.Parameters.AddWithValue("@l", "jari " + f);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        t.Commit();
                    }
                }
                AuditLog.Kat = "sidik-jari";
                AuditLog.Tulis(Text, "hapus " + pilih.Count + " jari ID " + id);
                MessageBox.Show(this, pilih.Count + " jari dihapus dari " + id + " di database.", Text);
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal menghapus: " + ex.Message, Text); }
            Muat();
        }

        void Salin()
        {
            string dari = txtDari.Text.Trim(), ke = txtKe.Text.Trim();
            List<int> pilih = new List<int>();
            string daftar = "";
            for (int f = 0; f < 10; f++)
            {
                if (!cek[f].Checked) { continue; }
                pilih.Add(f);
                daftar += "\r\n- " + Nama[f] + (f < 5 ? " kiri" : " kanan") + (cek[f].Text.EndsWith("(akan mengganti)") ? " (mengganti jari lama)" : "");
            }
            string tanya = "Salin jari berikut dari " + dari + " " + namaDari + " ke " + ke + " " + namaKe + "?" + daftar;
            if (!string.Equals(namaDari, namaKe, StringComparison.OrdinalIgnoreCase)) { tanya += "\r\n\r\nPERHATIAN: namanya berbeda. Pastikan orangnya sama."; }
            if (MessageBox.Show(this, tanya, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                {
                    byte[] kunci = Brankas.Buka(c);
                    if (kunci == null) { return; }
                    HdtDatabase.Cadangkan(c, Path.Combine(Path.GetDirectoryName(berkas), "hdt_sebelum_salin_jari_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sqlite"));
                    Tulis(c, kunci, dari, ke, pilih);
                }
                AuditLog.Kat = "sidik-jari";
                AuditLog.Tulis(Text, pilih.Count + " jari dari ID " + dari + " ke ID " + ke);
                if (MessageBox.Show(this, "Selesai disalin. Mesin belum berubah.\r\n\r\nHapus juga dari ID asal " + dari + " (pindahkan)?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes) { Hapus(dari, pilih); }
                Muat();
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal, tidak ada yang disalin: " + ex.Message, Text); }
        }

        static void Tulis(SQLiteConnection c, byte[] kunci, string dari, string ke, List<int> pilih)
        {
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT status FROM user_master WHERE id_mesin = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", ke);
                    if (!TemplateMaster.Layak(Convert.ToString(cmd.ExecuteScalar()))) { throw new InvalidOperationException("ID " + ke + " berstatus konflik atau nonaktif."); }
                }
                foreach (int f in pilih)
                {
                    byte[] blob; int versi, flag, panjang; string hash, asal, isi;
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT data, versi, flag, panjang, hash, asal_mesin FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", dari);
                        cmd.Parameters.AddWithValue("@j", f);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) { throw new InvalidOperationException("Jari sumber tidak ditemukan."); }
                            blob = (byte[])r.GetValue(0);
                            versi = Convert.ToInt32(r.GetValue(1)); flag = Convert.ToInt32(r.GetValue(2)); panjang = Convert.ToInt32(r.GetValue(3));
                            hash = Convert.ToString(r.GetValue(4)); asal = Convert.ToString(r.GetValue(5));
                        }
                    }
                    if (!TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(TemplateMaster.KonteksMaster, dari, f), out isi) || TemplateMaster.Sha(isi) != hash)
                    {
                        throw new InvalidOperationException("Isi jari tidak bisa dibuka.");
                    }
                    string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                    using (SQLiteCommand cmd = new SQLiteCommand(
                        "DELETE FROM template_master WHERE id_mesin = @i AND jari = @j; " +
                        "INSERT INTO template_master (id_mesin, jari, versi, flag, panjang, hash, data, asal_mesin, diubah) VALUES (@i, @j, @v, @f, @p, @h, @d, @a, @w); " +
                        "INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @r, @i, 'template_master', '', @b, 'salin jari')", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", ke); cmd.Parameters.AddWithValue("@j", f);
                        cmd.Parameters.AddWithValue("@v", versi); cmd.Parameters.AddWithValue("@f", flag);
                        cmd.Parameters.AddWithValue("@p", panjang); cmd.Parameters.AddWithValue("@h", hash);
                        cmd.Parameters.AddWithValue("@d", TemplateStore.Segel(kunci, isi, TemplateStore.Konteks(TemplateMaster.KonteksMaster, ke, f)));
                        cmd.Parameters.AddWithValue("@a", asal); cmd.Parameters.AddWithValue("@w", waktu);
                        cmd.Parameters.AddWithValue("@u", Environment.UserName + "@" + Environment.MachineName);
                        cmd.Parameters.AddWithValue("@r", Peran.NamaAktif);
                        cmd.Parameters.AddWithValue("@b", "jari " + f + " dari ID " + dari);
                        cmd.ExecuteNonQuery();
                    }
                }
                t.Commit();
            }
        }
    }
}