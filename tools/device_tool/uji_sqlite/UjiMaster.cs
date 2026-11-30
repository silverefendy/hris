using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMaster
{
    static int lulus;
    static int gagal;

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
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
            return o == null ? "" : Convert.ToString(o);
        }
    }

    static void Jalankan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static bool Menolak(SQLiteConnection c, string sql)
    {
        try { Jalankan(c, sql); return false; }
        catch (SQLiteException) { return true; }
    }

    static List<string> Kolom(SQLiteConnection c, string tabel)
    {
        List<string> hasil = new List<string>();
        using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA table_info(" + tabel + ")", c))
        using (SQLiteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read()) { hasil.Add(Convert.ToString(r["name"])); }
        }
        return hasil;
    }

    static bool Punya(List<string> ada, string daftar)
    {
        foreach (string k in daftar.Split(','))
        {
            if (!ada.Contains(k)) { return false; }
        }
        return true;
    }

    static int Cadangan(string folder)
    {
        return Directory.GetFiles(folder, "hdt_sebelum_v" + HdtDatabase.VersiSkema + "_*.sqlite").Length;
    }

    static void BuatV7(string berkas)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(berkas));
        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;Default Timeout=10;"))
        {
            c.Open();
            HdtDatabase.Migrasi(c);
            HdtDatabase.MigrasiV2(c);
            HdtDatabase.MigrasiV3(c);
            HdtDatabase.MigrasiV4(c);
            HdtDatabase.MigrasiV5(c);
            HdtDatabase.MigrasiV6(c);
            HdtDatabase.MigrasiV7(c);
            Jalankan(c, "INSERT INTO user_mesin (mesin, id_mesin, nama, privilege, aktif, diambil) VALUES ('Mesin A','12001','BUDI',0,1,'2026-11-30')");
            Jalankan(c, "INSERT INTO template_jari (mesin, id_mesin, jari, flag, versi, panjang, hash, data, diambil) VALUES ('Mesin A','12001',0,1,10,4,'abc',zeroblob(4),'2026-11-30')");
        }
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_master_" + Guid.NewGuid().ToString("N"));
        try { Uji(folder); }
        catch (Exception e) { Console.WriteLine("  GAGAL galat tak terduga: " + e); gagal++; }
        finally
        {
            SQLiteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { Directory.Delete(folder, true); } catch (Exception) { }
        }
        Console.WriteLine();
        Console.WriteLine("Hasil: " + lulus + " lulus, " + gagal + " gagal");
        return gagal == 0 ? 0 : 1;
    }

    static void Uji(string folder)
    {
        Console.WriteLine("Database baru");
        string fBaru = Path.Combine(folder, "baru");
        string bBaru = Path.Combine(fBaru, "uji.sqlite");
        using (SQLiteConnection c = HdtDatabase.Buka(bBaru))
        {
            Cek("M1", "versi terbaru, dua tabel master ada, tanpa cadangan",
                HdtDatabase.VersiSkema >= 8
                && Skalar(c, "PRAGMA user_version") == HdtDatabase.VersiSkema
                && Skalar(c, "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('user_master','template_master')") == 2
                && Cadangan(fBaru) == 0,
                "versi " + Skalar(c, "PRAGMA user_version"));
            Cek("M2", "kolom user_master dan template_master lengkap",
                Punya(Kolom(c, "user_master"), "id_mesin,nama_mesin,privilege,nomor_kartu,dokumen_hris,status,sumber,dibuat,diubah")
                && Punya(Kolom(c, "template_master"), "id_mesin,jari,versi,flag,panjang,hash,data,asal_mesin,diubah"), "");

            Jalankan(c, "INSERT INTO user_master (id_mesin) VALUES ('12001')");
            Cek("M3", "status bawaan draf; id_mesin ganda ditolak",
                Teks(c, "SELECT status FROM user_master WHERE id_mesin = '12001'") == "draf"
                && Menolak(c, "INSERT INTO user_master (id_mesin) VALUES ('12001')"), "");

            Jalankan(c, "INSERT INTO template_master (id_mesin, jari) VALUES ('12001', 1)");
            bool dobel = Menolak(c, "INSERT INTO template_master (id_mesin, jari) VALUES ('12001', 1)");
            Jalankan(c, "INSERT INTO template_master (id_mesin, jari) VALUES ('12001', 2)");
            Cek("M4", "template_master: ID + jari ganda ditolak, jari lain boleh",
                dobel && Skalar(c, "SELECT COUNT(*) FROM template_master WHERE id_mesin = '12001'") == 2, "");

            Cek("M5", "id_mesin NULL dan status NULL ditolak",
                Menolak(c, "INSERT INTO user_master (id_mesin) VALUES (NULL)")
                && Menolak(c, "INSERT INTO user_master (id_mesin, status) VALUES ('12002', NULL)"), "");
        }

        Console.WriteLine("Naik dari v7");
        string fNaik = Path.Combine(folder, "naik");
        string bNaik = Path.Combine(fNaik, "uji.sqlite");
        BuatV7(bNaik);
        using (SQLiteConnection c7 = new SQLiteConnection("Data Source=" + bNaik + ";Version=3;Default Timeout=10;"))
        {
            c7.Open();
            Cek("M6", "database v7 siap: versi 7, tanpa tabel master, 1 user, 1 template",
                Skalar(c7, "PRAGMA user_version") == 7
                && Skalar(c7, "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('user_master','template_master')") == 0
                && Skalar(c7, "SELECT COUNT(*) FROM user_mesin") == 1
                && Skalar(c7, "SELECT COUNT(*) FROM template_jari") == 1, "");
        }
        using (SQLiteConnection cn = HdtDatabase.Buka(bNaik))
        {
            Cek("M7", "naik ke versi terbaru dan tabel master ada",
                Skalar(cn, "PRAGMA user_version") == HdtDatabase.VersiSkema
                && Skalar(cn, "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('user_master','template_master')") == 2,
                "versi " + Skalar(cn, "PRAGMA user_version"));
            Cek("M8", "data lama utuh: 1 user (BUDI), 1 template",
                Skalar(cn, "SELECT COUNT(*) FROM user_mesin") == 1
                && Teks(cn, "SELECT nama FROM user_mesin WHERE id_mesin = '12001'") == "BUDI"
                && Skalar(cn, "SELECT COUNT(*) FROM template_jari") == 1, "");
            Cek("M9", "tepat 1 berkas cadangan terbentuk", Cadangan(fNaik) == 1, "cadangan " + Cadangan(fNaik));
            Jalankan(cn, "INSERT INTO user_master (id_mesin, nama_mesin) VALUES ('12001','BUDI')");
        }
        for (int i = 0; i < 3; i++)
        {
            using (SQLiteConnection ci = HdtDatabase.Buka(bNaik)) { }
        }
        using (SQLiteConnection ca = HdtDatabase.Buka(bNaik))
        {
            Cek("M10", "buka ulang 3 kali aman: 1 baris master, 2 tabel master, cadangan tetap 1",
                Skalar(ca, "SELECT COUNT(*) FROM user_master") == 1
                && Skalar(ca, "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('user_master','template_master')") == 2
                && Cadangan(fNaik) == 1, "");
        }

        Console.WriteLine("Database lebih baru");
        string bLebih = Path.Combine(Path.Combine(folder, "lebih_baru"), "uji.sqlite");
        using (SQLiteConnection cl = HdtDatabase.Buka(bLebih))
        {
            Jalankan(cl, "PRAGMA user_version = " + (HdtDatabase.VersiSkema + 1));
        }
        bool ditolak = false;
        string pesan = "";
        try
        {
            using (SQLiteConnection cx = HdtDatabase.Buka(bLebih)) { }
        }
        catch (InvalidOperationException e)
        {
            ditolak = true;
            pesan = e.Message;
        }
        Cek("M11", "database dari aplikasi lebih baru ditolak", ditolak, pesan);
    }
}