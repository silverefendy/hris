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
    // Menyalin dan menghapus jari di database. Mesin tidak disentuh.
    public class SalinJariForm : Form
    {
        class Orang
        {
            public string Id, Nama;
            public override string ToString() { return Id + " - " + Nama; }
        }

        // Kotak pencarian ID atau nama
        class Cari
        {
            public string Id, Nama;
            public Label Info = new Label();
            TextBox teks = new TextBox();
            ListBox daftar = new ListBox();
            bool diam;

            public Cari(Form f, int y, MethodInvoker berubah)
            {
                teks.SetBounds(150, y, 356, 24);
                Info.SetBounds(150, y + 26, 356, 18);
                Info.UseMnemonic = false;
                daftar.SetBounds(150, y + 25, 356, 140);
                daftar.Visible = false;
                f.Controls.Add(teks); f.Controls.Add(Info); f.Controls.Add(daftar);
                teks.TextChanged += delegate { if (!diam) { Muat(); berubah(); } };
                teks.KeyDown += delegate (object o, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Down && daftar.Visible) { daftar.Focus(); daftar.SelectedIndex = 0; e.Handled = true; }
                    if (e.KeyCode == Keys.Enter && daftar.Visible) { daftar.SelectedIndex = 0; Ambil(berubah); e.SuppressKeyPress = true; }
                };
                daftar.Click += delegate { Ambil(berubah); };
                daftar.KeyDown += delegate (object o, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { Ambil(berubah); } };
                MethodInvoker tutup = delegate { if (!teks.Focused && !daftar.Focused) { daftar.Visible = false; } };
                teks.Leave += delegate { if (f.IsHandleCreated) { f.BeginInvoke(tutup); } };
                daftar.Leave += delegate { if (f.IsHandleCreated) { f.BeginInvoke(tutup); } };
            }

            void Muat()
            {
                Id = null; Nama = null;
                daftar.Items.Clear();
                string q = teks.Text.Trim();
                if (q.Length > 0)
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, IFNULL(nama_mesin, '') FROM user_master WHERE id_mesin LIKE @a OR nama_mesin LIKE @b ORDER BY (id_mesin = @q) DESC, nama_mesin LIMIT 50", c))
                    {
                        cmd.Parameters.AddWithValue("@a", q + "%");
                        cmd.Parameters.AddWithValue("@b", "%" + q + "%");
                        cmd.Parameters.AddWithValue("@q", q);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                Orang o = new Orang();
                                o.Id = Convert.ToString(r.GetValue(0)); o.Nama = Convert.ToString(r.GetValue(1));
                                if (o.Id == q) { Id = o.Id; Nama = o.Nama; }
                                daftar.Items.Add(o);
                            }
                        }
                    }
                }
                daftar.Visible = daftar.Items.Count > 1 || (daftar.Items.Count == 1 && Id == null);
                if (daftar.Visible) { daftar.BringToFront(); }
            }

            public void Isi(string id)
            {
                teks.Text = id;
                daftar.Visible = false;
            }

            void Ambil(MethodInvoker berubah)
            {
                Orang o = daftar.SelectedItem as Orang;
                if (o == null) { return; }
                diam = true; teks.Text = o.ToString(); diam = false;
                Id = o.Id; Nama = o.Nama;
                daftar.Visible = false;
                berubah();
            }
        }

        static readonly string[] NamaJari = { "Kelingking", "Jari manis", "Jari tengah", "Telunjuk", "Jempol",
            "Jempol", "Telunjuk", "Jari tengah", "Jari manis", "Kelingking" };
        Cari asal, tujuan;
        CheckBox[] cek = new CheckBox[10];
        Button btnSalin, btnHapusAsal, btnHapusTujuan;
        Label lblBeda = new Label();
        Dictionary<int, string> jariAsal = new Dictionary<int, string>(), jariTujuan = new Dictionary<int, string>();

        public SalinJariForm()
        {
            Text = "Kelola sidik jari";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 400);
            Tulisan("1. ID asal", 14, 16, 130);
            Tulisan("2. Salin ke ID", 14, 66, 130);
            asal = new Cari(this, 14, delegate { Muat(); });
            tujuan = new Cari(this, 64, delegate { Muat(); });
            Tulisan("3. Centang jari (ketik ID atau nama di atas)", 14, 114, 480);
            Tulisan("Tangan kiri", 14, 140, 200);
            Tulisan("Tangan kanan", 270, 140, 200);
            for (int i = 0; i < 10; i++)
            {
                cek[i] = new CheckBox();
                cek[i].SetBounds(i < 5 ? 14 : 270, 164 + (i < 5 ? 4 - i : i - 5) * 30, 240, 24);
                cek[i].CheckedChanged += delegate { Tombol(); };
                Controls.Add(cek[i]);
            }
            lblBeda.SetBounds(14, 312, 492, 38);
            lblBeda.ForeColor = Color.Firebrick;
            Controls.Add(lblBeda);
            btnSalin = Buat("Salin jari", 14, 110);
            btnSalin.Click += delegate { Salin(); };
            btnHapusAsal = Buat("Hapus di asal", 132, 130);
            btnHapusAsal.Click += delegate { Tanya(false); };
            btnHapusTujuan = Buat("Hapus di tujuan", 270, 140);
            btnHapusTujuan.Click += delegate { Tanya(true); };
            Button tutup = Buat("Tutup", 420, 86);
            tutup.DialogResult = DialogResult.Cancel;
            CancelButton = tutup;
            Shown += delegate { Muat(); };
        }

        public SalinJariForm(string idAwal) : this()
        {
            if (idAwal.Length > 0) { asal.Isi(idAwal); }
        }

        void Tulisan(string teks, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = teks; l.SetBounds(x, y, w, 22);
            Controls.Add(l);
        }

        Button Buat(string teks, int x, int w)
        {
            Button b = new Button();
            b.Text = teks; b.SetBounds(x, 356, w, 34);
            Controls.Add(b);
            return b;
        }

        static Dictionary<int, string> Jari(SQLiteConnection c, string id)
        {
            Dictionary<int, string> h = new Dictionary<int, string>();
            if (id == null) { return h; }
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

        static string Belum(SQLiteConnection c, string id)
        {
            if (id == null) { return ""; }
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT COUNT(*) FROM (SELECT jari FROM template_jari WHERE id_mesin = @i AND jari NOT IN (SELECT jari FROM template_master WHERE id_mesin = @i) GROUP BY jari HAVING COUNT(DISTINCT hash) > 1)", c))
            {
                cmd.Parameters.AddWithValue("@i", id);
                int n = Convert.ToInt32(cmd.ExecuteScalar());
                return n == 0 ? "" : "ID " + id + ": " + n + " jari berbeda antar mesin belum dipilih (Pilih jari berbeda). ";
            }
        }

        void Muat()
        {
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    jariAsal = Jari(c, asal.Id);
                    jariTujuan = Jari(c, tujuan.Id);
                    lblBeda.Text = Belum(c, asal.Id) + Belum(c, tujuan.Id);
                }
                asal.Info.Text = asal.Id == null ? "" : asal.Id + " " + asal.Nama + " (" + jariAsal.Count + " jari)";
                tujuan.Info.Text = tujuan.Id == null ? "" : tujuan.Id + " " + tujuan.Nama + " (" + jariTujuan.Count + " jari)";
                for (int f = 0; f < 10; f++)
                {
                    bool a = jariAsal.ContainsKey(f), b = jariTujuan.ContainsKey(f);
                    cek[f].Checked = false;
                    cek[f].Enabled = a || b;
                    cek[f].Text = NamaJari[f] + (a ? (!b ? " (di asal)" : jariAsal[f] == jariTujuan[f] ? " (di keduanya, sama)" : " (di keduanya, beda)") : b ? " (di tujuan)" : " (tidak ada)");
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal membaca: " + ex.Message, Text); }
            Tombol();
        }

        List<int> Dicentang(Dictionary<int, string> milik)
        {
            List<int> l = new List<int>();
            for (int f = 0; f < 10; f++) { if (cek[f] != null && cek[f].Checked && milik.ContainsKey(f)) { l.Add(f); } }
            return l;
        }

        static string Daftar(List<int> pilih)
        {
            string s = "";
            foreach (int f in pilih) { s += "\r\n- " + NamaJari[f] + (f < 5 ? " kiri" : " kanan"); }
            return s;
        }

        void Tombol()
        {
            if (btnHapusTujuan == null) { return; }
            bool a = Dicentang(jariAsal).Count > 0;
            btnSalin.Enabled = a && tujuan.Id != null && tujuan.Id != asal.Id;
            btnHapusAsal.Enabled = a;
            btnHapusTujuan.Enabled = Dicentang(jariTujuan).Count > 0;
        }

        bool Ya(string tanya)
        {
            return MessageBox.Show(this, tanya, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void Tanya(bool diTujuan)
        {
            Cari o = diTujuan ? tujuan : asal;
            List<int> pilih = Dicentang(diTujuan ? jariTujuan : jariAsal);
            if (Ya("Hapus jari berikut dari " + o.Id + " " + o.Nama + " di database?" + Daftar(pilih) + "\r\n\r\nMesin tidak berubah.")) { Hapus(o.Id, pilih); }
        }

        static string Waktu() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture); }

        static void Cadangkan(SQLiteConnection c, string nama)
        {
            string berkas = HdtDatabase.BerkasDefault();
            HdtDatabase.Cadangkan(c, Path.Combine(Path.GetDirectoryName(berkas), "hdt_sebelum_" + nama + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".sqlite"));
        }

        static void Catat(SQLiteConnection c, SQLiteTransaction t, string id, string isi, string catatan)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @r, @i, 'template_master', '', @b, @c)", c, t))
            {
                cmd.Parameters.AddWithValue("@w", Waktu());
                cmd.Parameters.AddWithValue("@u", Environment.UserName + "@" + Environment.MachineName);
                cmd.Parameters.AddWithValue("@r", Peran.NamaAktif);
                cmd.Parameters.AddWithValue("@i", id);
                cmd.Parameters.AddWithValue("@b", isi);
                cmd.Parameters.AddWithValue("@c", catatan);
                cmd.ExecuteNonQuery();
            }
        }

        void Hapus(string id, List<int> pilih)
        {
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    if (Brankas.Buka(c) == null) { return; }
                    Cadangkan(c, "hapus_jari");
                    using (SQLiteTransaction t = c.BeginTransaction())
                    {
                        foreach (int f in pilih)
                        {
                            using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                            {
                                cmd.Parameters.AddWithValue("@i", id); cmd.Parameters.AddWithValue("@j", f);
                                cmd.ExecuteNonQuery();
                            }
                            Catat(c, t, id, "jari " + f, "hapus jari");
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
            string dari = asal.Id, ke = tujuan.Id;
            List<int> pilih = Dicentang(jariAsal);
            string tanya = "Salin jari berikut dari " + dari + " " + asal.Nama + " ke " + ke + " " + tujuan.Nama + "?" + Daftar(pilih);
            foreach (int f in pilih) { if (jariTujuan.ContainsKey(f) && jariTujuan[f] != jariAsal[f]) { tanya += "\r\n\r\nAda jari lama di tujuan yang akan diganti."; break; } }
            if (!string.Equals(asal.Nama, tujuan.Nama, StringComparison.OrdinalIgnoreCase)) { tanya += "\r\n\r\nPERHATIAN: namanya berbeda. Pastikan orangnya sama."; }
            if (!Ya(tanya)) { return; }
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    byte[] kunci = Brankas.Buka(c);
                    if (kunci == null) { return; }
                    Cadangkan(c, "salin_jari");
                    Tulis(c, kunci, dari, ke, pilih);
                }
                AuditLog.Kat = "sidik-jari";
                AuditLog.Tulis(Text, pilih.Count + " jari dari ID " + dari + " ke ID " + ke);
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal, tidak ada yang disalin: " + ex.Message, Text); return; }
            if (Ya("Selesai disalin. Mesin belum berubah.\r\n\r\nHapus juga dari ID asal " + dari + "?\r\nYes = pindahkan, No = salin saja.")) { Hapus(dari, pilih); }
            else { Muat(); }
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
                    byte[] blob; int versi, flag, panjang; string hash, sumber, isi;
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT data, versi, flag, panjang, hash, asal_mesin FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", dari); cmd.Parameters.AddWithValue("@j", f);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) { throw new InvalidOperationException("Jari sumber tidak ditemukan."); }
                            blob = (byte[])r.GetValue(0);
                            versi = Convert.ToInt32(r.GetValue(1)); flag = Convert.ToInt32(r.GetValue(2)); panjang = Convert.ToInt32(r.GetValue(3));
                            hash = Convert.ToString(r.GetValue(4)); sumber = Convert.ToString(r.GetValue(5));
                        }
                    }
                    if (!TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(TemplateMaster.KonteksMaster, dari, f), out isi) || TemplateMaster.Sha(isi) != hash)
                    {
                        throw new InvalidOperationException("Isi jari tidak bisa dibuka.");
                    }
                    using (SQLiteCommand cmd = new SQLiteCommand(
                        "DELETE FROM template_master WHERE id_mesin = @i AND jari = @j; " +
                        "INSERT INTO template_master (id_mesin, jari, versi, flag, panjang, hash, data, asal_mesin, diubah) VALUES (@i, @j, @v, @f, @p, @h, @d, @a, @w)", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", ke); cmd.Parameters.AddWithValue("@j", f);
                        cmd.Parameters.AddWithValue("@v", versi); cmd.Parameters.AddWithValue("@f", flag);
                        cmd.Parameters.AddWithValue("@p", panjang); cmd.Parameters.AddWithValue("@h", hash);
                        cmd.Parameters.AddWithValue("@d", TemplateStore.Segel(kunci, isi, TemplateStore.Konteks(TemplateMaster.KonteksMaster, ke, f)));
                        cmd.Parameters.AddWithValue("@a", sumber); cmd.Parameters.AddWithValue("@w", Waktu());
                        cmd.ExecuteNonQuery();
                    }
                    Catat(c, t, ke, "jari " + f + " dari ID " + dari, "salin jari");
                }
                t.Commit();
            }
        }
    }
}