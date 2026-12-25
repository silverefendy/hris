using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Security.Cryptography;

namespace HrisDeviceTool.Data
{
    public class VarianJari
    {
        public string Id = "";
        public string Nama = "";
        public int Jari;
        public string Mesin = "";
        public string Hash = "";
        public string Diambil = "";
        public bool DipakaiMaster;
        public bool Selesai;
    }

    // Jari yang isinya berbeda antar mesin. Manusia memilih satu; tidak ada pilihan otomatis.
    // Hanya mengubah template_master. template_jari dan mesin tidak disentuh.
    public static class PilihJari
    {
        public static List<VarianJari> Daftar(SQLiteConnection c, LaporanTemplateMaster lap)
        {
            List<VarianJari> hasil = new List<VarianJari>();
            foreach (JariBeda b in lap.DaftarBeda)
            {
                string nama = "";
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama_mesin FROM user_master WHERE id_mesin = @i", c))
                {
                    cmd.Parameters.AddWithValue("@i", b.Id);
                    object o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value) { nama = Convert.ToString(o); }
                }
                string hashMaster = HashMaster(c, null, b.Id, b.Jari);
                List<VarianJari> grup = new List<VarianJari>();
                bool selesai = false;
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT mesin, hash, diambil FROM template_jari WHERE id_mesin = @i AND jari = @j ORDER BY mesin", c))
                {
                    cmd.Parameters.AddWithValue("@i", b.Id);
                    cmd.Parameters.AddWithValue("@j", b.Jari);
                    using (SQLiteDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            VarianJari v = new VarianJari();
                            v.Id = b.Id; v.Nama = nama; v.Jari = b.Jari;
                            v.Mesin = Convert.ToString(r.GetValue(0));
                            v.Hash = Convert.ToString(r.GetValue(1));
                            v.Diambil = Convert.ToString(r.GetValue(2), CultureInfo.InvariantCulture);
                            v.DipakaiMaster = hashMaster.Length > 0 && v.Hash == hashMaster;
                            selesai = selesai || v.DipakaiMaster;
                            grup.Add(v);
                        }
                    }
                }
                foreach (VarianJari v in grup) { v.Selesai = selesai; hasil.Add(v); }
            }
            return hasil;
        }

        static string HashMaster(SQLiteConnection c, SQLiteTransaction t, string id, int jari)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT hash FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
            {
                cmd.Parameters.AddWithValue("@i", id);
                cmd.Parameters.AddWithValue("@j", jari);
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? "" : Convert.ToString(o);
            }
        }

        // Jadikan jari dari satu mesin sebagai master. false bila sudah sama. Satu transaksi.
        public static bool Jadikan(SQLiteConnection c, byte[] kunci, string id, int jari, string mesin, string pengguna, string peran)
        {
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT status FROM user_master WHERE id_mesin = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    if (!TemplateMaster.Layak(Convert.ToString(cmd.ExecuteScalar())))
                    {
                        throw new InvalidOperationException("Status master ID " + id + " tidak boleh diberi jari (konflik, nonaktif, atau belum ada).");
                    }
                }
                byte[] blob = null;
                int versi = 0, flag = 0, panjang = 0;
                string hash = "";
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT data, versi, flag, panjang, hash FROM template_jari WHERE mesin = @m AND id_mesin = @i AND jari = @j", c, t))
                {
                    cmd.Parameters.AddWithValue("@m", mesin);
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@j", jari);
                    using (SQLiteDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) { throw new InvalidOperationException("Jari tidak ditemukan di snapshot mesin itu."); }
                        if (!r.IsDBNull(0)) { blob = (byte[])r.GetValue(0); }
                        versi = Convert.ToInt32(r.GetValue(1));
                        flag = Convert.ToInt32(r.GetValue(2));
                        panjang = Convert.ToInt32(r.GetValue(3));
                        hash = Convert.ToString(r.GetValue(4));
                    }
                }
                string lama = HashMaster(c, t, id, jari);
                if (lama == hash) { return false; }

                string isi;
                bool terbuka;
                try { terbuka = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(mesin, id, jari), out isi); }
                catch (CryptographicException) { terbuka = false; isi = ""; }
                if (!terbuka || TemplateMaster.Sha(isi) != hash) { throw new InvalidOperationException("Isi jari tidak bisa dibuka dengan kata sandi ini."); }

                string konteks = TemplateStore.Konteks(TemplateMaster.KonteksMaster, id, jari);
                string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@j", jari);
                    cmd.ExecuteNonQuery();
                }
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO template_master (id_mesin, jari, versi, flag, panjang, hash, data, asal_mesin, diubah) VALUES (@i, @j, @v, @f, @p, @h, @d, @a, @w)", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@j", jari);
                    cmd.Parameters.AddWithValue("@v", versi);
                    cmd.Parameters.AddWithValue("@f", flag);
                    cmd.Parameters.AddWithValue("@p", panjang);
                    cmd.Parameters.AddWithValue("@h", hash);
                    cmd.Parameters.AddWithValue("@d", TemplateStore.Segel(kunci, isi, konteks));
                    cmd.Parameters.AddWithValue("@a", mesin);
                    cmd.Parameters.AddWithValue("@w", waktu);
                    cmd.ExecuteNonQuery();
                }
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @p, @i, 'template_master', @l, @b, 'pilih manual')", c, t))
                {
                    cmd.Parameters.AddWithValue("@w", waktu);
                    cmd.Parameters.AddWithValue("@u", pengguna);
                    cmd.Parameters.AddWithValue("@p", peran);
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@l", lama.Length == 0 ? "kosong" : "jari " + jari + " lain");
                    cmd.Parameters.AddWithValue("@b", "jari " + jari + " (" + mesin + ")");
                    cmd.ExecuteNonQuery();
                }
                t.Commit();
                return true;
            }
        }
    }
}
