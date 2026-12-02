using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterBaru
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

    static string TeksSql(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
        {
            object o = cmd.ExecuteScalar();
            if (o == null || o == DBNull.Value) { return null; }
            return Convert.ToString(o);
        }
    }

    static void Jalan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static void U(SQLiteConnection c, string mesin, string id, string nama)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_mesin (mesin, id_mesin, nama, privilege, aktif, diambil) VALUES (@m, @i, @n, 0, 1, '2026-12-02')", c))
        {
            cmd.Parameters.AddWithValue("@m", mesin);
            cmd.Parameters.AddWithValue("@i", id);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.ExecuteNonQuery();
        }
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_masterbaru_" + Guid.NewGuid().ToString("N"));
        try { Uji(Path.Combine(folder, "uji.sqlite"), Path.Combine(folder, "kosong.sqlite")); }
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

    static void Uji(string berkas, string kosong)
    {
        string P = "uji@pc";
        string R = "manager";
        string pesan;
        using (SQLiteConnection ck = HdtDatabase.Buka(kosong))
        {
            string id0 = MasterBaru.IdBerikutnya(ck, 0, out pesan);
            Cek("BR1", "database kosong: ID pertama 10001, kolom no_induk dan department ada di user_master",
                id0 == "10001" && pesan == "" && Skalar(ck, "SELECT COUNT(*) FROM pragma_table_info('user_master') WHERE name IN ('no_induk','department')") == 2
                && HdtDatabase.VersiSkema >= 10 && Skalar(ck, "PRAGMA user_version") == HdtDatabase.VersiSkema, id0);
        }
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            U(c, "A", "277", "LAMA");
            U(c, "A", "12273", "TERAKHIR");
            U(c, "B", "12273", "TERAKHIR");
            U(c, "A", "99901", "UJI");
            U(c, "A", "WPH-24060", "HARIAN");
            Jalan(c, "INSERT INTO karyawan_hris (dokumen, nama, id_finger, no_induk) VALUES ('EMP-1', 'Budi', '12000', 'B-2412-0001')");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif, nama_tampil, is_group) VALUES ('DEPT-A', NULL, 1, 'Dept A', 0)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif, nama_tampil, is_group) VALUES ('DEPT-G', NULL, 1, 'Grup G', 1)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif, nama_tampil, is_group) VALUES ('DEPT-X', NULL, 0, 'Mati', 0)");

            string id1 = MasterBaru.IdBerikutnya(c, 0, out pesan);
            string id2 = MasterBaru.IdBerikutnya(c, 12300, out pesan);
            Cek("BR2", "terbesar lokal 12273 (99901 dan WPH-24060 diabaikan): berikutnya 12274; dengan terbesar server 12300 menjadi 12301",
                MasterBaru.TerbesarLokal(c) == 12273 && id1 == "12274" && id2 == "12301", MasterBaru.TerbesarLokal(c) + "/" + id1 + "/" + id2);

            List<string[]> dd = MasterBaru.DaftarDepartment(c);
            Cek("BR3", "daftar department hanya yang bukan grup dan aktif (DEPT-A, tampil Dept A)",
                dd.Count == 1 && dd[0][0] == "DEPT-A" && dd[0][1] == "Dept A", dd.Count.ToString());

            string baru1;
            string h1 = MasterBaru.Buat(c, "  Joko   Susilo ", "B-2412-0002", "DEPT-A", P, R, 0, out baru1);
            Cek("BR4", "buat: ID 12274, nama dirapikan, status manual, sumber aplikasi, privilege 0, tanpa dokumen HRIS, No Induk dan department tersimpan, 1 baris log",
                h1 == "" && baru1 == "12274"
                && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '12274'") == "Joko Susilo"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '12274'") == "manual"
                && TeksSql(c, "SELECT sumber FROM user_master WHERE id_mesin = '12274'") == "aplikasi"
                && TeksSql(c, "SELECT privilege FROM user_master WHERE id_mesin = '12274'") == "0"
                && TeksSql(c, "SELECT dokumen_hris FROM user_master WHERE id_mesin = '12274'") == null
                && TeksSql(c, "SELECT no_induk FROM user_master WHERE id_mesin = '12274'") == "B-2412-0002"
                && TeksSql(c, "SELECT department FROM user_master WHERE id_mesin = '12274'") == "DEPT-A"
                && Skalar(c, "SELECT COUNT(*) FROM master_log WHERE id_mesin = '12274' AND kolom = 'baris_baru'") == 1, h1 + "/" + baru1);

            string baru2;
            string h2 = MasterBaru.Buat(c, "Siti", "", "", P, R, 0, out baru2);
            Cek("BR5", "buat kedua tanpa No Induk dan department: ID 12275 (user_master ikut dihitung), kolom NULL",
                h2 == "" && baru2 == "12275"
                && TeksSql(c, "SELECT no_induk FROM user_master WHERE id_mesin = '12275'") == null
                && TeksSql(c, "SELECT department FROM user_master WHERE id_mesin = '12275'") == null, h2 + "/" + baru2);

            long log0 = Skalar(c, "SELECT COUNT(*) FROM master_log");
            long um0 = Skalar(c, "SELECT COUNT(*) FROM user_master");
            string x;
            string v1 = MasterBaru.Buat(c, "   ", "", "", P, R, 0, out x);
            string v2 = MasterBaru.Buat(c, "Rani", "b-2412-0002", "", P, R, 0, out x);
            string v3 = MasterBaru.Buat(c, "Rani", "B-2412-0001", "", P, R, 0, out x);
            string v4 = MasterBaru.Buat(c, "Rani", "", "TIDAK-ADA", P, R, 0, out x);
            string v5 = MasterBaru.Buat(c, "Rani", "", "DEPT-G", P, R, 0, out x);
            string v6 = MasterBaru.Buat(c, "Rani", "", "DEPT-X", P, R, 0, out x);
            string v7 = MasterBaru.Buat(c, new string('A', MasterUbah.MaksNama + 1), "", "", P, R, 0, out x);
            Cek("BR6", "ditolak tanpa mengubah apa pun: nama kosong, No Induk ganda (huruf besar/kecil diabaikan) di master dan di HRIS, department tidak ada, grup, tidak aktif, nama terlalu panjang",
                v1.Length > 0 && v2.Length > 0 && v3.Length > 0 && v4.Length > 0 && v5.Length > 0 && v6.Length > 0 && v7.Length > 0
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == log0 && Skalar(c, "SELECT COUNT(*) FROM user_master") == um0, "");

            MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("BR7", "tulis ulang dari mesin tidak menyentuh baris aplikasi (nama tetap, status manual); baris mesin 277 dan 12273 ditambah",
                TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '12274'") == "Joko Susilo"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '12274'") == "manual"
                && Skalar(c, "SELECT COUNT(*) FROM user_master") == um0 + 2, "");

            Jalan(c, "INSERT INTO user_master (id_mesin, status) VALUES ('98999', 'draf')");
            string id9 = MasterBaru.IdBerikutnya(c, 0, out pesan);
            Cek("BR8", "rentang habis (terbesar 98999): ID kosong dengan pesan alasan",
                id9 == "" && pesan.Length > 0, pesan);
        }
    }
}