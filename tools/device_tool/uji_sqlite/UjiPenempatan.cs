using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiPenempatan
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

    static void Jalan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static long IdTerakhir(SQLiteConnection c)
    {
        return Skalar(c, "SELECT MAX(id) FROM penempatan_aturan");
    }

    static string Gabung(List<string> l)
    {
        if (l == null) { return "(tidak ada)"; }
        return string.Join(",", l.ToArray());
    }

    static int Jumlah(PenempatanHasil h, string mesin)
    {
        int n;
        h.PerMesin.TryGetValue(mesin, out n);
        return n;
    }

    static void UserUji(SQLiteConnection c, string id, string nama, string dokumen, string status, string dept)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_master (id_mesin, nama_mesin, privilege, dokumen_hris, status, sumber, dibuat, diubah, department) VALUES (@i, @n, 0, @d, @s, 'mesin', '2026-12-07', '2026-12-07', @p)", c))
        {
            cmd.Parameters.AddWithValue("@i", id);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@d", dokumen == null ? (object)DBNull.Value : dokumen);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@p", dept == null ? (object)DBNull.Value : dept);
            cmd.ExecuteNonQuery();
        }
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_penempatan_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            Uji(Path.Combine(folder, "uji.sqlite"));
        }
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
        if (gagal == 0) { Console.WriteLine("SEMUA LULUS"); }
        return gagal == 0 ? 0 : 1;
    }

    static void Uji(string berkas)
    {
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            long versi = Skalar(c, "PRAGMA user_version");
            long ada = Skalar(c, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'penempatan_aturan'");
            Cek("P1", "skema v11 dan tabel penempatan_aturan ada", versi >= 11 && ada == 1, "versi " + versi);

            Jalan(c, "INSERT INTO mesin (nama, ip) VALUES ('Kiri', '10.0.0.1')");
            Jalan(c, "INSERT INTO mesin (nama, ip) VALUES ('Sizing', '10.0.0.2')");
            Jalan(c, "INSERT INTO mesin (nama, ip) VALUES ('Cemara', '10.0.0.3')");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif) VALUES ('Produksi', '', 1)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif) VALUES ('Sizing Prod', 'Produksi', 1)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif) VALUES ('Kantor', '', 1)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif) VALUES ('LoopA', 'LoopB', 1)");
            Jalan(c, "INSERT INTO department_hris (nama, induk, aktif) VALUES ('LoopB', 'LoopA', 1)");
            Jalan(c, "INSERT INTO karyawan_hris (dokumen, nama, id_finger, no_induk, department, status) VALUES ('EMP-1', 'Budi', '10001', 'N1', 'Produksi', 'Aktif')");
            Jalan(c, "INSERT INTO karyawan_hris (dokumen, nama, id_finger, no_induk, department, status) VALUES ('EMP-3', 'Cici', '10003', 'N3', 'Kantor', 'Aktif')");
            UserUji(c, "10001", "Budi", "EMP-1", "draf", null);
            UserUji(c, "10002", "Dedi", null, "draf", "sizing prod");
            UserUji(c, "10003", "Cici", "EMP-3", "dikonfirmasi", null);
            UserUji(c, "10004", "Eka", null, "nonaktif", "Produksi");
            UserUji(c, "10005", "Fani", null, "draf", null);
            UserUji(c, "10006", "Gita", null, "draf", "Gudang X");

            string r = PenempatanDb.Tambah(c, "department", "Produksi", "kiri", true, "uji", "manager");
            long id1 = IdTerakhir(c);
            PenempatanHasil h = PenempatanDb.Hitung(c);
            Cek("P2", "department Produksi + sub ke Kiri: 10001 dan 10002 saja", r == "" && Jumlah(h, "Kiri") == 2 && h.PerId.ContainsKey("10001") && h.PerId.ContainsKey("10002") && !h.PerId.ContainsKey("10004") && !h.PerId.ContainsKey("10003"), "Kiri=" + Jumlah(h, "Kiri") + " r=" + r);

            string dup = PenempatanDb.Tambah(c, "department", "produksi", "Kiri", true, "uji", "manager");
            Cek("P3", "aturan kembar ditolak", dup != "", dup);

            long sebelum = Skalar(c, "SELECT COUNT(*) FROM penempatan_aturan");
            string t1 = PenempatanDb.Tambah(c, "department", "Produksi", "TidakAda", true, "uji", "manager");
            string t2 = PenempatanDb.Tambah(c, "department", "DeptHantu", "Kiri", true, "uji", "manager");
            string t3 = PenempatanDb.Tambah(c, "ngawur", "10001", "Kiri", true, "uji", "manager");
            string t4 = PenempatanDb.Tambah(c, "orang", "", "Kiri", true, "uji", "manager");
            string t5 = PenempatanDb.Tambah(c, "kecuali", "*", "Kiri", true, "uji", "manager");
            long sesudah = Skalar(c, "SELECT COUNT(*) FROM penempatan_aturan");
            Cek("P4", "mesin/department tidak ada, tipe salah, nilai kosong, kecuali * ditolak", t1 != "" && t2 != "" && t3 != "" && t4 != "" && t5 != "" && sebelum == sesudah, t1 + " | " + t2 + " | " + t3 + " | " + t4 + " | " + t5);

            r = PenempatanDb.Tambah(c, "orang", "10003", "*", true, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P5", "orang 10003 ke semua mesin", r == "" && Gabung(h.PerId.ContainsKey("10003") ? h.PerId["10003"] : null) == "Cemara,Kiri,Sizing", Gabung(h.PerId.ContainsKey("10003") ? h.PerId["10003"] : null));

            r = PenempatanDb.Tambah(c, "kecuali", "10003", "Sizing", true, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P6", "pengecualian 10003 dari Sizing", r == "" && Gabung(h.PerId["10003"]) == "Cemara,Kiri", Gabung(h.PerId["10003"]));

            r = PenempatanDb.SetAktif(c, id1, false, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P7", "aturan nonaktif diabaikan", r == "" && Jumlah(h, "Kiri") == 1 && !h.PerId.ContainsKey("10001"), "Kiri=" + Jumlah(h, "Kiri"));
            r = PenempatanDb.SetAktif(c, id1, true, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P7b", "aturan diaktifkan lagi", r == "" && Jumlah(h, "Kiri") == 3, "Kiri=" + Jumlah(h, "Kiri"));

            r = PenempatanDb.Tambah(c, "department", "Produksi", "Cemara", false, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P8", "tanpa sub-department: hanya 10001 ke Cemara, 10002 tidak", r == "" && Gabung(h.PerId["10001"]) == "Cemara,Kiri" && Gabung(h.PerId["10002"]) == "Kiri", Gabung(h.PerId["10001"]) + " / " + Gabung(h.PerId["10002"]));

            r = PenempatanDb.Tambah(c, "orang", "*", "Sizing", true, "uji", "manager");
            long id5 = IdTerakhir(c);
            h = PenempatanDb.Hitung(c);
            Cek("P9", "semua orang ke Sizing: 4 ID (10003 dikecualikan, 10004 nonaktif tidak ikut)", r == "" && Jumlah(h, "Sizing") == 4 && !h.PerId.ContainsKey("10004"), "Sizing=" + Jumlah(h, "Sizing"));

            r = PenempatanDb.Hapus(c, id5, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P10", "hapus aturan", r == "" && Jumlah(h, "Sizing") == 0, "Sizing=" + Jumlah(h, "Sizing"));

            r = PenempatanDb.Tambah(c, "orang", "99999", "Kiri", true, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P11", "aturan untuk ID yang tidak ada di master dihitung sebagai peringatan", r == "" && h.AturanIdTidakAda == 1, "AturanIdTidakAda=" + h.AturanIdTidakAda);

            r = PenempatanDb.Tambah(c, "department", "LoopA", "Kiri", true, "uji", "manager");
            h = PenempatanDb.Hitung(c);
            Cek("P12", "siklus pohon department tidak membuat proses menggantung", r == "", "");

            PenempatanDiagnosa d = PenempatanDb.Diagnosa(c);
            bool asing = d.DepartmentTidakDikenal.Count == 1 && d.DepartmentTidakDikenal[0] == "Gudang X (1)";
            Cek("P13", "diagnosa: 5 user aktif, 1 tanpa department, 1 department tidak dikenal", d.TotalUser == 5 && d.TanpaDepartment == 1 && asing, d.TotalUser + "/" + d.TanpaDepartment + "/" + string.Join(";", d.DepartmentTidakDikenal.ToArray()));

            long log = Skalar(c, "SELECT COUNT(*) FROM master_log WHERE kolom = 'penempatan'");
            Cek("P14", "setiap perubahan aturan tercatat di master_log", log >= 8, "baris log " + log);

            long um = Skalar(c, "SELECT COUNT(*) FROM user_master");
            Cek("P15", "user_master tidak berubah (6 baris)", um == 6, "baris " + um);
        }
    }
}