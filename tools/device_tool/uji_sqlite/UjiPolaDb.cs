using System;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiPolaDb
{
    static int lulus;
    static int gagal;

    const string ShiftDetail = "{'start_time':'08:00:00','end_time':'16:00:00','crosses_midnight':0,'duration_minutes':480,'break_minutes':60,'late_tolerance_min':5,'early_leave_tolerance_min':5,'window_before_min':120,'late_limit_min':120,'window_after_min':240,'min_out_after_in_min':60,'overtime_min_minutes':30}";

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
    }

    static string J(string s) { return s.Replace("'", "\""); }

    static string Dasar()
    {
        return "{'message':{'dari':'2026-11-01','sampai':'2026-11-03',"
            + "'kolom':['tanggal','shift','wajib','works','libur','off','sumber'],"
            + "'pola':["
            + "{'nama':'Pola 1 - Shift A','jumlah':2,'baris':[['2026-11-01','Shift A',1,1,0,0,'Jadwal Mingguan'],['2026-11-02','Shift A',1,1,0,0,'Jadwal Mingguan']]},"
            + "{'nama':'Pola 2 - Shift B','jumlah':1,'baris':[['2026-11-01','Shift B',1,1,0,0,'Rotasi'],['2026-11-03','',0,0,0,1,'Rotasi']]}"
            + "],"
            + "'tautan':[['101','Pola 1 - Shift A'],['102','Pola 1 - Shift A'],['201','Pola 2 - Shift B']],"
            + "'shift':{'Shift A':" + ShiftDetail + ",'Shift B':" + ShiftDetail + "},"
            + "'diproses':3,'peringatan':['Peringatan uji']}}";
    }

    static bool Ditolak(string sumber)
    {
        try { PolaDb.BacaRespons(J(sumber)); return false; }
        catch (FormatException) { return true; }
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

    static DateTime D(int y, int m, int d) { return new DateTime(y, m, d); }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_pola_" + Guid.NewGuid().ToString("N"));
        string berkas = Path.Combine(folder, "uji.sqlite");
        try { Uji(berkas); }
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

    static void Uji(string berkas)
    {
        Console.WriteLine("Membaca balasan server");
        PolaHris h = PolaDb.BacaRespons(J(Dasar()));
        Cek("R1", "balasan valid: 2 pola, 3 tautan, 2 shift, 1 peringatan",
            h.Pola.Count == 2 && h.Tautan.Count == 3 && h.Shift.Count == 2 && h.Diproses == 3 && h.Peringatan.Count == 1,
            h.Pola.Count + "/" + h.Tautan.Count + "/" + h.Shift.Count);
        Cek("R2", "isi pola benar",
            h.Pola[0].Nama == "Pola 1 - Shift A" && h.Pola[0].Baris.Count == 2 && h.Pola[0].Baris[0].Shift == "Shift A"
            && h.Pola[1].Baris[1].Off == 1 && h.Pola[1].Baris[1].Shift == "", "");
        Cek("R3", "nama pola ganda ditolak", Ditolak(Dasar().Replace("Pola 2 - Shift B", "Pola 1 - Shift A")), "");
        Cek("R4", "kolom hilang ditolak", Ditolak(Dasar().Replace("'off'", "'offx'")), "");
        Cek("R5", "tanggal di luar rentang ditolak", Ditolak(Dasar().Replace("['2026-11-03','',", "['2026-12-03','',")), "");
        Cek("R6", "ID ganda ditolak", Ditolak(Dasar().Replace("['201','Pola 2 - Shift B']", "['101','Pola 2 - Shift B']")), "");
        Cek("R7", "tautan ke pola yang tidak ada ditolak", Ditolak(Dasar().Replace("['201','Pola 2 - Shift B']", "['201','Pola 9']")), "");
        Cek("R8", "jumlah tautan tidak cocok ditolak", Ditolak(Dasar().Replace("'jumlah':2", "'jumlah':3")), "");
        Cek("R9", "tanggal ganda dalam satu pola ditolak",
            Ditolak(Dasar().Replace("['2026-11-02','Shift A',1,1,0,0,'Jadwal Mingguan']", "['2026-11-01','Shift A',1,1,0,0,'Jadwal Mingguan']")), "");
        Cek("R10", "balasan tanpa bagian message ditolak", Ditolak("{'x':1}"), "");

        Console.WriteLine("Database lokal");
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            Cek("S1", "skema terbaru dan tiga tabel pola ada",
                Skalar(c, "PRAGMA user_version") == HdtDatabase.VersiSkema
                && Skalar(c, "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('pola_shift','jadwal_karyawan','salin_pola')") == 3,
                "versi " + Skalar(c, "PRAGMA user_version"));
            Cek("S2", "Mencakup false pada database kosong", !PolaDb.Mencakup(c, D(2026, 11, 1), D(2026, 11, 3)), "");

            Jalankan(c, "INSERT INTO aturan_shift (nama) VALUES ('Lama')");
            Jalankan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal) VALUES ('999', '2026-11-01')");
            PolaDb.Simpan(c, h, new DateTime(2026, 11, 30, 10, 0, 0));
            Cek("S3", "simpan: 4 baris pola, 3 tautan, 2 aturan, 1 catatan (2 pola, 3 karyawan, 4 baris)",
                Skalar(c, "SELECT COUNT(*) FROM pola_shift") == 4
                && Skalar(c, "SELECT COUNT(*) FROM jadwal_karyawan") == 3
                && Skalar(c, "SELECT COUNT(*) FROM aturan_shift") == 2
                && Skalar(c, "SELECT COUNT(*) FROM salin_pola") == 1
                && Skalar(c, "SELECT pola FROM salin_pola ORDER BY id DESC LIMIT 1") == 2
                && Skalar(c, "SELECT karyawan FROM salin_pola ORDER BY id DESC LIMIT 1") == 3
                && Skalar(c, "SELECT baris FROM salin_pola ORDER BY id DESC LIMIT 1") == 4, "");
            Cek("S4", "ID 201 menunjuk Pola 2", Teks(c, "SELECT pola FROM jadwal_karyawan WHERE id_mesin = '201'") == "Pola 2 - Shift B", "");
            Cek("S5", "aturan shift lama diganti", Skalar(c, "SELECT COUNT(*) FROM aturan_shift WHERE nama = 'Lama'") == 0, "");
            Cek("S6", "jadwal_shift lama tidak tersentuh", Skalar(c, "SELECT COUNT(*) FROM jadwal_shift") == 1, "");

            PolaDb.Simpan(c, h, new DateTime(2026, 11, 30, 11, 0, 0));
            Cek("S7", "simpan ulang mengganti, bukan menambah (4, 3, catatan 2)",
                Skalar(c, "SELECT COUNT(*) FROM pola_shift") == 4
                && Skalar(c, "SELECT COUNT(*) FROM jadwal_karyawan") == 3
                && Skalar(c, "SELECT COUNT(*) FROM salin_pola") == 2, "");

            bool ditolak = false;
            try { PolaDb.Simpan(c, new PolaHris(), DateTime.Now); }
            catch (InvalidOperationException) { ditolak = true; }
            Cek("S8", "salinan kosong ditolak dan data lama utuh",
                ditolak && Skalar(c, "SELECT COUNT(*) FROM pola_shift") == 4
                && Skalar(c, "SELECT COUNT(*) FROM jadwal_karyawan") == 3
                && Skalar(c, "SELECT COUNT(*) FROM salin_pola") == 2, "");

            Cek("S9", "Mencakup: rentang di dalam salinan true, di luar false",
                PolaDb.Mencakup(c, D(2026, 11, 1), D(2026, 11, 3))
                && PolaDb.Mencakup(c, D(2026, 11, 1), D(2026, 11, 2))
                && PolaDb.Mencakup(c, D(2026, 11, 2), D(2026, 11, 3))
                && !PolaDb.Mencakup(c, D(2026, 10, 31), D(2026, 11, 2))
                && !PolaDb.Mencakup(c, D(2026, 11, 2), D(2026, 11, 4)), "");
        }
    }
}