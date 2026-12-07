using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace HrisDeviceTool.Data
{
    public class CalonJari
    {
        public string Id = "";
        public int Jari;
        public int Versi;
        public int Flag;
        public int Panjang;
        public string Hash = "";
        public string Asal = "";
        public int JumlahMesin;
        public string Isi = "";
    }

    public class JariBeda
    {
        public string Id = "";
        public int Jari;
        public List<string> Mesin = new List<string>();
        public List<string> Hash = new List<string>();
    }

    public class LaporanTemplateMaster
    {
        public int BarisTemplate;
        public int IdLayak;
        public int DilewatiTanpaMaster;
        public int DilewatiStatus;
        public int TidakBisaDibuka;
        public List<CalonJari> Baris = new List<CalonJari>();
        public List<JariBeda> DaftarBeda = new List<JariBeda>();
    }

    public class HasilTemplateMaster
    {
        public int Calon;
        public int Ditambah;
        public int TanpaPerubahan;
        public int Dilewati;
        public int IdBerubah;
        public bool Ditulis;
    }

    // Menyusun template_master dari template_jari (snapshot per mesin).
    // Hitung: hanya membaca. Terapkan(tulis=false): pratinjau. Terapkan(tulis=true): satu transaksi, semua atau tidak sama sekali.
    // Template tidak pernah ditulis ke mesin, dan template_jari tidak diubah.
    public static class TemplateMaster
    {
        // Pengganti nama mesin pada konteks segel, supaya baris master tidak bisa dipindah ke baris mesin.
        public const string KonteksMaster = "MASTER";

        sealed class Kandidat
        {
            public string Mesin = "";
            public int Flag;
            public int Versi;
            public int Panjang;
            public string Hash = "";
            public string Isi = "";
            public string Diambil = "";
        }

        static string Teks(object o)
        {
            if (o == null || o == DBNull.Value) { return ""; }
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }

        static int Angka(object o)
        {
            if (o == null || o == DBNull.Value) { return 0; }
            return Convert.ToInt32(o, CultureInfo.InvariantCulture);
        }

        public static string Sha(string s)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder sb = new StringBuilder();
                foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(s))) { sb.Append(x.ToString("x2")); }
                return sb.ToString();
            }
        }

        // ID dengan status ini boleh ikut. konflik dan nonaktif dilewati (jari tidak digabung).
        public static bool Layak(string status)
        {
            return status == "draf" || status == "manual" || status == "dikonfirmasi";
        }

        public static LaporanTemplateMaster Hitung(SQLiteConnection c, byte[] kunci)
        {
            LaporanTemplateMaster lap = new LaporanTemplateMaster();
            Dictionary<string, string> status = new Dictionary<string, string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, status FROM user_master", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string st = Teks(r.GetValue(1));
                    status[Teks(r.GetValue(0))] = st;
                    if (Layak(st)) { lap.IdLayak++; }
                }
            }

            Dictionary<string, List<Kandidat>> grup = new Dictionary<string, List<Kandidat>>();
            List<string> urutan = new List<string>();
            Dictionary<string, string> kunciId = new Dictionary<string, string>();
            Dictionary<string, int> kunciJari = new Dictionary<string, int>();

            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT mesin, id_mesin, jari, flag, versi, panjang, hash, data, diambil FROM template_jari ORDER BY id_mesin, jari, mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lap.BarisTemplate++;
                    string mesin = Teks(r.GetValue(0));
                    string id = Teks(r.GetValue(1));
                    int jari = Angka(r.GetValue(2));
                    string st;
                    if (!status.TryGetValue(id, out st)) { lap.DilewatiTanpaMaster++; continue; }
                    if (!Layak(st)) { lap.DilewatiStatus++; continue; }

                    byte[] blob = null;
                    if (!r.IsDBNull(7)) { blob = (byte[])r.GetValue(7); }
                    string isi = "";
                    bool terbuka = false;
                    try { terbuka = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(mesin, id, jari), out isi); }
                    catch (CryptographicException) { terbuka = false; }
                    if (!terbuka || Sha(isi) != Teks(r.GetValue(6))) { lap.TidakBisaDibuka++; continue; }

                    Kandidat k = new Kandidat();
                    k.Mesin = mesin;
                    k.Flag = Angka(r.GetValue(3));
                    k.Versi = Angka(r.GetValue(4));
                    k.Panjang = Angka(r.GetValue(5));
                    k.Hash = Teks(r.GetValue(6));
                    k.Isi = isi;
                    k.Diambil = Teks(r.GetValue(8));

                    string kk = id + "|" + jari.ToString(CultureInfo.InvariantCulture);
                    List<Kandidat> daftar;
                    if (!grup.TryGetValue(kk, out daftar))
                    {
                        daftar = new List<Kandidat>();
                        grup[kk] = daftar;
                        urutan.Add(kk);
                        kunciId[kk] = id;
                        kunciJari[kk] = jari;
                    }
                    daftar.Add(k);
                }
            }

            foreach (string kk in urutan)
            {
                List<Kandidat> daftar = grup[kk];
                bool sama = true;
                for (int i = 1; i < daftar.Count; i++)
                {
                    if (daftar[i].Hash != daftar[0].Hash) { sama = false; }
                }
                if (sama)
                {
                    // Isi sama di semua mesin: ambil yang paling baru ditarik (seri: mesin pertama menurut nama).
                    Kandidat terbaik = daftar[0];
                    for (int i = 1; i < daftar.Count; i++)
                    {
                        if (string.CompareOrdinal(daftar[i].Diambil, terbaik.Diambil) > 0) { terbaik = daftar[i]; }
                    }
                    CalonJari j = new CalonJari();
                    j.Id = kunciId[kk];
                    j.Jari = kunciJari[kk];
                    j.Versi = terbaik.Versi;
                    j.Flag = terbaik.Flag;
                    j.Panjang = terbaik.Panjang;
                    j.Hash = terbaik.Hash;
                    j.Asal = terbaik.Mesin;
                    j.JumlahMesin = daftar.Count;
                    j.Isi = terbaik.Isi;
                    lap.Baris.Add(j);
                }
                else
                {
                    // Isi berbeda antar mesin: tidak ditulis, harus dipilih manusia.
                    JariBeda b = new JariBeda();
                    b.Id = kunciId[kk];
                    b.Jari = kunciJari[kk];
                    foreach (Kandidat k in daftar)
                    {
                        b.Mesin.Add(k.Mesin);
                        b.Hash.Add(k.Hash.Substring(0, Math.Min(8, k.Hash.Length)));
                    }
                    lap.DaftarBeda.Add(b);
                }
            }
            return lap;
        }

        static void Catat(SQLiteConnection c, SQLiteTransaction t, string waktu, string id, string baru)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(
                "INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @p, @i, @k, NULL, @b, @c)", c, t))
            {
                cmd.Parameters.AddWithValue("@w", waktu);
                cmd.Parameters.AddWithValue("@u", "skrip");
                cmd.Parameters.AddWithValue("@p", "tulis_template_master");
                cmd.Parameters.AddWithValue("@i", id);
                cmd.Parameters.AddWithValue("@k", "template_master");
                cmd.Parameters.AddWithValue("@b", baru);
                cmd.Parameters.AddWithValue("@c", "M3b-2");
                cmd.ExecuteNonQuery();
            }
        }

        public static HasilTemplateMaster Terapkan(SQLiteConnection c, LaporanTemplateMaster lap, byte[] kunci, bool tulis)
        {
            HasilTemplateMaster h = new HasilTemplateMaster();
            h.Ditulis = tulis;
            string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            SQLiteTransaction t = null;
            if (tulis) { t = c.BeginTransaction(); }
            try
            {
                List<CalonJari> baru = new List<CalonJari>();
                foreach (CalonJari b in lap.Baris)
                {
                    h.Calon++;
                    bool ada = false;
                    string hashLama = "";
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT hash FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", b.Id);
                        cmd.Parameters.AddWithValue("@j", b.Jari);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read()) { ada = true; hashLama = Teks(r.GetValue(0)); }
                        }
                    }
                    if (ada)
                    {
                        // Baris master yang sudah ada tidak pernah ditimpa oleh skrip ini.
                        if (hashLama == b.Hash) { h.TanpaPerubahan++; } else { h.Dilewati++; }
                        continue;
                    }
                    h.Ditambah++;
                    if (!tulis) { continue; }

                    byte[] segel = TemplateStore.Segel(kunci, b.Isi, TemplateStore.Konteks(KonteksMaster, b.Id, b.Jari));
                    using (SQLiteCommand cmd = new SQLiteCommand(
                        "INSERT INTO template_master (id_mesin, jari, versi, flag, panjang, hash, data, asal_mesin, diubah) VALUES (@i, @j, @v, @f, @p, @h, @d, @a, @w)", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", b.Id);
                        cmd.Parameters.AddWithValue("@j", b.Jari);
                        cmd.Parameters.AddWithValue("@v", b.Versi);
                        cmd.Parameters.AddWithValue("@f", b.Flag);
                        cmd.Parameters.AddWithValue("@p", b.Panjang);
                        cmd.Parameters.AddWithValue("@h", b.Hash);
                        cmd.Parameters.AddWithValue("@d", segel);
                        cmd.Parameters.AddWithValue("@a", b.Asal);
                        cmd.Parameters.AddWithValue("@w", waktu);
                        cmd.ExecuteNonQuery();
                    }
                    baru.Add(b);
                }

                if (tulis)
                {
                    // Baca balik semua baris baru: harus terbuka dengan konteks master dan sama persis dengan aslinya.
                    foreach (CalonJari b in baru)
                    {
                        byte[] blob = null;
                        string hashBaca = "";
                        using (SQLiteCommand cmd = new SQLiteCommand("SELECT data, hash FROM template_master WHERE id_mesin = @i AND jari = @j", c, t))
                        {
                            cmd.Parameters.AddWithValue("@i", b.Id);
                            cmd.Parameters.AddWithValue("@j", b.Jari);
                            using (SQLiteDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    if (!r.IsDBNull(0)) { blob = (byte[])r.GetValue(0); }
                                    hashBaca = Teks(r.GetValue(1));
                                }
                            }
                        }
                        string balik;
                        if (!TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(KonteksMaster, b.Id, b.Jari), out balik)
                            || balik != b.Isi || hashBaca != b.Hash || Sha(balik) != b.Hash)
                        {
                            throw new InvalidOperationException("Verifikasi gagal untuk ID " + b.Id + " jari " + b.Jari + ". Tidak ada yang disimpan.");
                        }
                    }

                    // Catatan perubahan: satu baris per ID.
                    Dictionary<string, List<string>> perId = new Dictionary<string, List<string>>();
                    List<string> urutanId = new List<string>();
                    foreach (CalonJari b in baru)
                    {
                        List<string> l;
                        if (!perId.TryGetValue(b.Id, out l)) { l = new List<string>(); perId[b.Id] = l; urutanId.Add(b.Id); }
                        l.Add(b.Jari.ToString(CultureInfo.InvariantCulture) + " (" + b.Asal + ")");
                    }
                    foreach (string id in urutanId)
                    {
                        Catat(c, t, waktu, id, "jari " + string.Join(", ", perId[id].ToArray()));
                    }
                    h.IdBerubah = urutanId.Count;
                    t.Commit();
                }
            }
            catch
            {
                if (t != null) { t.Rollback(); }
                throw;
            }
            finally
            {
                if (t != null) { t.Dispose(); }
            }
            return h;
        }
    }
}