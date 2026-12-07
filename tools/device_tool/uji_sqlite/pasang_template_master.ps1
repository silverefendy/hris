# pasang_template_master.ps1 - M3b-2 (template jari ke master, hanya membaca mesin)
# Membuat 5 berkas di tools\device_tool. Aman diulang (berkas yang sama ditimpa).
# Pemakaian: powershell -ExecutionPolicy Bypass -File .\pasang_template_master.ps1 [-Repo "D:\Git\hris"]
param([string]$Repo = "D:\Git\hris")
$ErrorActionPreference = "Stop"
$t = Join-Path $Repo "tools\device_tool"
if (-not (Test-Path (Join-Path $t "src\TemplateStore.cs"))) { Write-Host "Folder tidak cocok (src\TemplateStore.cs tidak ada): $t"; return }
$utf8 = New-Object System.Text.UTF8Encoding($true)
function Simpan-Berkas([string]$rel, [string]$isi) {
    $p = Join-Path $t $rel
    [System.IO.File]::WriteAllText($p, $isi, $utf8)
    Write-Host ("Dibuat: " + $p)
}

$k = @'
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
'@

Simpan-Berkas "src\TemplateMaster.cs" $k

$k = @'
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiTemplateMaster
{
    static int gagal = 0;

    static void Cek(string kode, string uraian, bool ok, string info)
    {
        if (!ok) { gagal++; }
        Console.WriteLine((ok ? "OK     " : "GAGAL  ") + kode + " " + uraian + (info.Length > 0 ? "  |  " + info : ""));
    }

    static long Skalar(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
    }

    static string Teks(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
        {
            object o = cmd.ExecuteScalar();
            return (o == null || o == DBNull.Value) ? "" : Convert.ToString(o);
        }
    }

    static void Jalan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static SQLiteConnection BuatDb(string berkas)
    {
        SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;");
        c.Open();
        Jalan(c, "CREATE TABLE user_mesin (mesin TEXT NOT NULL, id_mesin TEXT NOT NULL, jumlah_jari INTEGER, PRIMARY KEY (mesin, id_mesin))");
        Jalan(c, "CREATE TABLE template_jari (mesin TEXT NOT NULL, id_mesin TEXT NOT NULL, jari INTEGER NOT NULL, flag INTEGER, versi INTEGER, panjang INTEGER, hash TEXT, data BLOB, diambil TEXT, PRIMARY KEY (mesin, id_mesin, jari))");
        Jalan(c, "CREATE TABLE user_master (id_mesin TEXT NOT NULL PRIMARY KEY, nama_mesin TEXT, privilege INTEGER, nomor_kartu TEXT, dokumen_hris TEXT, status TEXT NOT NULL DEFAULT 'draf', sumber TEXT, dibuat TEXT, diubah TEXT)");
        Jalan(c, "CREATE TABLE template_master (id_mesin TEXT NOT NULL, jari INTEGER NOT NULL, versi INTEGER, flag INTEGER, panjang INTEGER, hash TEXT, data BLOB, asal_mesin TEXT, diubah TEXT, PRIMARY KEY (id_mesin, jari))");
        Jalan(c, "CREATE TABLE master_log (id INTEGER PRIMARY KEY AUTOINCREMENT, waktu TEXT NOT NULL, pengguna TEXT, peran TEXT, id_mesin TEXT NOT NULL, kolom TEXT, nilai_lama TEXT, nilai_baru TEXT, catatan TEXT)");
        string[] master = new string[] { "12001|draf", "12002|draf", "12003|konflik", "12004|nonaktif", "12005|dikonfirmasi" };
        foreach (string m in master)
        {
            string[] p = m.Split('|');
            Jalan(c, "INSERT INTO user_master (id_mesin, nama_mesin, status) VALUES ('" + p[0] + "', 'FIKTIF " + p[0] + "', '" + p[1] + "')");
        }
        return c;
    }

    static BarisTemplate T(string id, int jari, string isi)
    {
        BarisTemplate b = new BarisTemplate();
        b.Id = id;
        b.Jari = jari;
        b.Flag = 1;
        b.Panjang = isi.Length;
        b.Isi = isi;
        return b;
    }

    static void Isi(SQLiteConnection c, string mesin, byte[] kunci, params BarisTemplate[] baris)
    {
        TemplateStore.Simpan(c, mesin, 10, new List<BarisTemplate>(baris), kunci);
    }

    static void IsiData(SQLiteConnection c, byte[] kunci)
    {
        Isi(c, "Sizing", kunci, T("12001", 3, "AAAA"), T("12001", 5, "BBBB"), T("12002", 1, "CCCC"), T("12003", 1, "EEEE"), T("12004", 1, "HHHH"), T("99901", 1, "GGGG"));
        Isi(c, "Finishing", kunci, T("12001", 3, "AAAA"), T("12002", 1, "DDDD"));
        Isi(c, "Kanan", kunci, T("12005", 2, "FFFF"));
        Jalan(c, "UPDATE template_jari SET diambil = '2026-12-01 10:00:00' WHERE mesin = 'Sizing'");
        Jalan(c, "UPDATE template_jari SET diambil = '2026-12-02 10:00:00' WHERE mesin = 'Finishing'");
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_tm_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try { Uji(folder); }
        catch (Exception e) { Console.WriteLine("GAGAL  galat tak terduga: " + e); gagal++; }
        finally { try { SQLiteConnection.ClearAllPools(); Directory.Delete(folder, true); } catch { } }
        Console.WriteLine();
        Console.WriteLine(gagal == 0 ? "SEMUA LULUS" : "ADA YANG GAGAL: " + gagal);
        return gagal == 0 ? 0 : 1;
    }

    static void Uji(string folder)
    {
        Console.WriteLine("Uji TemplateMaster (database sementara, data fiktif)");
        byte[] kunci = TemplateStore.KunciBaru();
        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "a.sqlite")))
        {
            IsiData(c, kunci);
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Cek("T1", "hitung: 9 baris, 1 tanpa master, 2 dilewati status, 3 jari siap, 1 beda, 3 ID layak",
                lap.BarisTemplate == 9 && lap.DilewatiTanpaMaster == 1 && lap.DilewatiStatus == 2
                && lap.Baris.Count == 3 && lap.DaftarBeda.Count == 1 && lap.IdLayak == 3 && lap.TidakBisaDibuka == 0,
                lap.BarisTemplate + "/" + lap.DilewatiTanpaMaster + "/" + lap.DilewatiStatus + "/" + lap.Baris.Count + "/" + lap.DaftarBeda.Count + "/" + lap.IdLayak);
            Cek("T1b", "jari beda adalah 12002 jari 1 dengan dua mesin",
                lap.DaftarBeda[0].Id == "12002" && lap.DaftarBeda[0].Jari == 1 && lap.DaftarBeda[0].Mesin.Count == 2, "");

            HasilTemplateMaster pr = TemplateMaster.Terapkan(c, lap, kunci, false);
            Cek("T2", "pratinjau: 3 ditambah, tidak menulis apa pun",
                pr.Ditambah == 3 && !pr.Ditulis && Skalar(c, "select count(*) from template_master") == 0 && Skalar(c, "select count(*) from master_log") == 0, "");

            HasilTemplateMaster tl = TemplateMaster.Terapkan(c, lap, kunci, true);
            Cek("T3", "tulis: 3 ditambah, 2 ID tercatat di master_log",
                tl.Ditambah == 3 && tl.Ditulis && tl.IdBerubah == 2
                && Skalar(c, "select count(*) from template_master") == 3 && Skalar(c, "select count(*) from master_log") == 2,
                Skalar(c, "select count(*) from template_master") + " baris, log " + Skalar(c, "select count(*) from master_log"));

            Cek("T4", "asal 12001 jari 3 = Finishing (paling baru ditarik)",
                Teks(c, "select asal_mesin from template_master where id_mesin='12001' and jari=3") == "Finishing", "");

            byte[] blob = null;
            using (SQLiteCommand q = new SQLiteCommand("select data from template_master where id_mesin='12001' and jari=3", c)) { blob = (byte[])q.ExecuteScalar(); }
            string isi;
            bool bukaMaster = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(TemplateMaster.KonteksMaster, "12001", 3), out isi);
            Cek("T5", "baris master terbuka dengan konteks master dan isinya sama", bukaMaster && isi == "AAAA", "");
            string isi2;
            bool bukaMesin = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks("Sizing", "12001", 3), out isi2);
            Cek("T6", "baris master TIDAK terbuka dengan konteks mesin (terikat ke master)", !bukaMesin, "");

            string hashAsli = Teks(c, "select hash from template_jari where mesin='Sizing' and id_mesin='12001' and jari=3");
            string hashMaster = Teks(c, "select hash from template_master where id_mesin='12001' and jari=3");
            Cek("T7", "hash master = hash template mesin", hashAsli.Length == 64 && hashAsli == hashMaster, "");

            Cek("T8", "template_jari tidak berubah (9 baris)", Skalar(c, "select count(*) from template_jari") == 9, "");

            LaporanTemplateMaster lap2 = TemplateMaster.Hitung(c, kunci);
            HasilTemplateMaster ulang = TemplateMaster.Terapkan(c, lap2, kunci, true);
            Cek("T9", "ulang: 0 ditambah, 3 tanpa perubahan, log tidak bertambah",
                ulang.Ditambah == 0 && ulang.TanpaPerubahan == 3 && Skalar(c, "select count(*) from master_log") == 2, "");

            Jalan(c, "UPDATE template_master SET hash = 'x' WHERE id_mesin='12005' AND jari=2");
            LaporanTemplateMaster lap3 = TemplateMaster.Hitung(c, kunci);
            HasilTemplateMaster dil = TemplateMaster.Terapkan(c, lap3, kunci, true);
            Cek("T10", "baris master yang berbeda tidak ditimpa (dilewati 1)",
                dil.Dilewati == 1 && dil.TanpaPerubahan == 2 && Teks(c, "select hash from template_master where id_mesin='12005' and jari=2") == "x", "");

            LaporanTemplateMaster salah = TemplateMaster.Hitung(c, TemplateStore.KunciBaru());
            Cek("T11", "kunci salah: 6 tidak bisa dibuka, 0 calon",
                salah.TidakBisaDibuka == 6 && salah.Baris.Count == 0 && salah.DaftarBeda.Count == 0, salah.TidakBisaDibuka + "/" + salah.Baris.Count);
        }

        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "b.sqlite")))
        {
            IsiData(c, kunci);
            Jalan(c, "CREATE TRIGGER gagal_uji BEFORE INSERT ON template_master WHEN NEW.jari = 5 BEGIN SELECT RAISE(ABORT, 'uji gagal'); END");
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            bool galat = false;
            try { TemplateMaster.Terapkan(c, lap, kunci, true); } catch (Exception) { galat = true; }
            Cek("T12", "gagal di tengah: semua dibatalkan (master dan log kosong)",
                galat && Skalar(c, "select count(*) from template_master") == 0 && Skalar(c, "select count(*) from master_log") == 0, "");
        }

        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "c.sqlite")))
        {
            IsiData(c, kunci);
            Jalan(c, "UPDATE template_jari SET data = x'0102030405' WHERE mesin='Kanan' AND id_mesin='12005'");
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Cek("T13", "data rusak satu baris: dilaporkan, yang lain tetap diproses",
                lap.TidakBisaDibuka == 1 && lap.Baris.Count == 2, lap.TidakBisaDibuka + "/" + lap.Baris.Count);
        }
    }
}
'@

Simpan-Berkas "uji_sqlite\UjiTemplateMaster.cs" $k

$k = @'
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Threading;
using HrisDeviceTool;
using HrisDeviceTool.Data;

// Menyusun template_master dari template_jari. Bawaan: pratinjau. Tulis: argumen kedua "tulis".
// Tidak menyentuh mesin. Kata sandi akun (manager ke atas) dibutuhkan untuk membuka kunci template.
public static class TulisTemplateMaster
{
    static string BacaSandi()
    {
        Console.Write("Kata sandi akun yang punya akses template (manager/direksi/administrator): ");
        StringBuilder sb = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) { break; }
            if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) { sb.Length = sb.Length - 1; } continue; }
            if (k.KeyChar != '\0') { sb.Append(k.KeyChar); }
        }
        Console.WriteLine();
        return sb.ToString();
    }

    static byte[] BukaKunci(SQLiteConnection c)
    {
        Dictionary<string, byte[]> d = TemplateStore.BacaKunci(c);
        if (d.Count == 0) { return null; }
        for (int coba = 0; coba < 3; coba++)
        {
            string sandi = BacaSandi();
            foreach (KeyValuePair<string, byte[]> kv in d)
            {
                string teks;
                if (!Crypto.TryDecrypt(kv.Value, sandi, out teks)) { continue; }
                try
                {
                    byte[] kunci = Convert.FromBase64String(teks);
                    if (kunci.Length == 64) { return kunci; }
                }
                catch (FormatException) { }
            }
            Console.WriteLine("Kata sandi itu tidak membuka kunci template.");
            Thread.Sleep(800);
        }
        return null;
    }

    static bool AdaTabel(SQLiteConnection c, string nama)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("SELECT count(*) FROM sqlite_master WHERE type='table' AND name=@n", c))
        {
            cmd.Parameters.AddWithValue("@n", nama);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    public static int Main(string[] args)
    {
        if (args.Length < 1) { Console.WriteLine("Pemakaian: TulisTemplateMaster.exe <berkas hdt.sqlite> [tulis]"); return 2; }
        string db = args[0];
        bool tulis = args.Length > 1 && args[1] == "tulis";
        if (!File.Exists(db)) { Console.WriteLine("Database tidak ditemukan: " + db); return 2; }

        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + db + ";Version=3;Default Timeout=10;"))
        {
            c.Open();
            foreach (string tabel in new string[] { "user_master", "template_jari", "template_master", "master_log", "kunci_template" })
            {
                if (!AdaTabel(c, tabel))
                {
                    Console.WriteLine("Tabel \"" + tabel + "\" tidak ada. Buka HrisDeviceTool.exe versi terbaru sekali (naik skema), lalu ulangi.");
                    return 2;
                }
            }
            Console.WriteLine(tulis ? "MODE TULIS" : "MODE PRATINJAU (tidak ada yang ditulis)");
            byte[] kunci = BukaKunci(c);
            if (kunci == null)
            {
                Console.WriteLine("Kunci template tidak dibuka (belum ada kunci, atau kata sandi salah). Berhenti.");
                return 1;
            }

            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Console.WriteLine();
            Console.WriteLine("Baris template_jari (semua mesin)         : " + lap.BarisTemplate);
            Console.WriteLine("ID master yang layak (draf/manual/dikonfirmasi): " + lap.IdLayak);
            Console.WriteLine("Dilewati, ID tidak ada di master          : " + lap.DilewatiTanpaMaster + "  (ID uji, bukan angka, dsb.)");
            Console.WriteLine("Dilewati, master konflik atau nonaktif    : " + lap.DilewatiStatus);
            Console.WriteLine("Tidak bisa dibuka (kunci salah/data rusak): " + lap.TidakBisaDibuka);
            Console.WriteLine("Jari unik siap masuk master               : " + lap.Baris.Count);
            Console.WriteLine("Jari beda antar mesin (dipilih manual)    : " + lap.DaftarBeda.Count);

            if (lap.TidakBisaDibuka > 0 && lap.Baris.Count == 0)
            {
                Console.WriteLine();
                Console.WriteLine("Tidak ada satu pun yang bisa dibuka. Kemungkinan besar kata sandi/kunci tidak cocok dengan database ini. Berhenti.");
                return 1;
            }

            if (lap.DaftarBeda.Count > 0)
            {
                string csv = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(db)), "template_beda_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
                StringBuilder sb = new StringBuilder("id,jari,mesin,hash8\r\n");
                int tampil = 0;
                foreach (JariBeda b in lap.DaftarBeda)
                {
                    for (int i = 0; i < b.Mesin.Count; i++)
                    {
                        sb.Append(b.Id).Append(',').Append(b.Jari).Append(',').Append(b.Mesin[i]).Append(',').Append(b.Hash[i]).Append("\r\n");
                    }
                    if (tampil < 10)
                    {
                        Console.WriteLine("  beda: ID " + b.Id + " jari " + b.Jari + " di " + string.Join(", ", b.Mesin.ToArray()));
                        tampil++;
                    }
                }
                File.WriteAllText(csv, sb.ToString(), new UTF8Encoding(false));
                if (lap.DaftarBeda.Count > 10) { Console.WriteLine("  ... dan " + (lap.DaftarBeda.Count - 10) + " lagi."); }
                Console.WriteLine("Daftar lengkap (tanpa isi template): " + csv);
            }

            HasilTemplateMaster h = TemplateMaster.Terapkan(c, lap, kunci, tulis);
            Console.WriteLine();
            Console.WriteLine(tulis ? "HASIL TULIS" : "HASIL PRATINJAU");
            Console.WriteLine("Jari ditambah ke master   : " + h.Ditambah);
            Console.WriteLine("Sudah ada dan sama        : " + h.TanpaPerubahan);
            Console.WriteLine("Sudah ada tapi beda (tidak ditimpa): " + h.Dilewati);
            if (tulis) { Console.WriteLine("ID yang tercatat di master_log: " + h.IdBerubah + ". Semua baris dibaca balik dan cocok."); }
            return 0;
        }
    }
}
'@

Simpan-Berkas "uji_sqlite\TulisTemplateMaster.cs" $k

$k = @'
# Mengompilasi dan menjalankan uji TemplateMaster dengan data fiktif. Tidak menyentuh database sungguhan.
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
$lib = Join-Path $akar "lib"
$dll = Join-Path $lib "System.Data.SQLite.dll"
$nat = Join-Path $lib "x86\SQLite.Interop.dll"
if (-not (Test-Path $dll) -or -not (Test-Path $nat)) { Write-Host "Pustaka belum ada di $lib."; exit 1 }
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin, (Join-Path $bin "x86") | Out-Null
Copy-Item $dll $bin -Force
Copy-Item $nat (Join-Path $bin "x86") -Force
Copy-Item $nat $bin -Force
& $csc /nologo /target:exe /platform:x86 "/out:$bin\UjiTemplateMaster.exe" "/reference:$dll" "$dir\UjiTemplateMaster.cs" "$akar\src\TemplateMaster.cs" "$akar\src\TemplateStore.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
Write-Host "Kompilasi OK. Menjalankan uji..."
Write-Host ""
& "$bin\UjiTemplateMaster.exe"
exit $LASTEXITCODE
'@

Simpan-Berkas "uji_sqlite\jalankan_templatemaster.ps1" $k

$k = @'
# Menyusun template_master dari template_jari. Bawaan: pratinjau. Tulis: .\tulis_template_master.ps1 -Tulis
# Tidak menyentuh mesin absensi. Meminta kata sandi akun yang punya akses template (manager ke atas).
param([string]$Db = "", [switch]$Tulis)
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
if ($Db -eq "") { $Db = Join-Path $akar "bin\data\db\hdt.sqlite" }
if (-not (Test-Path $Db)) { Write-Host "Database tidak ditemukan: $Db"; return }
if ($Tulis) {
    if (Get-Process -Name "HrisDeviceTool" -ErrorAction SilentlyContinue) {
        Write-Host "GAGAL: tutup HrisDeviceTool.exe dulu." -ForegroundColor Red
        return
    }
    $cad = Join-Path (Split-Path $Db -Parent) ("hdt_sebelum_template_master_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".sqlite")
    Copy-Item $Db $cad -Force
    Write-Host ("Cadangan: " + $cad)
}
$lib = Join-Path $akar "lib"
$dll = Join-Path $lib "System.Data.SQLite.dll"
$nat = Join-Path $lib "x86\SQLite.Interop.dll"
if (-not (Test-Path $dll) -or -not (Test-Path $nat)) { Write-Host "Pustaka belum ada di $lib."; return }
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin, (Join-Path $bin "x86") | Out-Null
Copy-Item $dll $bin -Force
Copy-Item $nat (Join-Path $bin "x86") -Force
Copy-Item $nat $bin -Force
& $csc /nologo /target:exe /platform:x86 "/out:$bin\TulisTemplateMaster.exe" "/reference:$dll" "$dir\TulisTemplateMaster.cs" "$akar\src\TemplateMaster.cs" "$akar\src\TemplateStore.cs" "$akar\src\Crypto.cs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "Kompilasi GAGAL"
} else {
    if ($Tulis) { & "$bin\TulisTemplateMaster.exe" $Db "tulis" } else { & "$bin\TulisTemplateMaster.exe" $Db }
}
'@

Simpan-Berkas "uji_sqlite\tulis_template_master.ps1" $k

Write-Host ""
Write-Host "Selesai (5 berkas). Langkah berikutnya: jalankan uji, lalu pratinjau."
