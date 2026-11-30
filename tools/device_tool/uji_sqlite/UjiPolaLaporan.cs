using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiPolaLaporan
{
    static int lulus;
    static int gagal;

    const string Det = "{'start_time':'08:00:00','end_time':'16:00:00','crosses_midnight':0,'duration_minutes':480,'break_minutes':60,'late_tolerance_min':5,'early_leave_tolerance_min':5,'window_before_min':120,'late_limit_min':120,'window_after_min':240,'min_out_after_in_min':60,'overtime_min_minutes':30}";

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
    }

    static string Json()
    {
        string s = "{'message':{'dari':'2026-11-01','sampai':'2026-11-03',"
            + "'kolom':['tanggal','shift','wajib','works','libur','off','sumber'],"
            + "'pola':["
            + "{'nama':'Pola 1','jumlah':2,'baris':[['2026-11-01','Shift A',1,1,0,0,'uji'],['2026-11-02','Shift A',1,1,0,0,'uji'],['2026-11-03','',0,0,0,1,'uji']]},"
            + "{'nama':'Pola 2','jumlah':1,'baris':[['2026-11-01','Shift B',1,1,0,0,'uji'],['2026-11-02','',0,0,1,0,'uji'],['2026-11-03','Shift B',1,1,0,0,'uji']]}"
            + "],"
            + "'tautan':[['101','Pola 1'],['102','Pola 1'],['201','Pola 2']],"
            + "'shift':{'Shift A':" + Det + ",'Shift B':" + Det + "},"
            + "'diproses':3,'peringatan':[]}}";
        return s.Replace("'", "\"");
    }

    static void Jalankan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static long Skalar(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
    }

    static void Tap(SQLiteConnection c, string mesin, string id, string waktu)
    {
        Jalankan(c, "INSERT INTO log_absensi (mesin, id_mesin, waktu, verifikasi, status, workcode, diambil) VALUES ('"
            + mesin + "', '" + id + "', '" + waktu + "', 1, 255, 0, '2026-11-30 10:00:00')");
    }

    static string Kunci(BarisHarian b) { return b.Id + "|" + b.Tanggal.ToString("yyyy-MM-dd"); }

    static string Ringkas(BarisHarian b)
    {
        HasilHari x = b.Hasil;
        return x.Status + "|" + x.Catatan + "|" + x.AdaMasuk + "|" + x.AdaPulang + "|"
            + (x.AdaMasuk ? x.Masuk.ToString("yyyy-MM-dd HH:mm:ss") : "") + "|"
            + (x.AdaPulang ? x.Pulang.ToString("yyyy-MM-dd HH:mm:ss") : "") + "|" + b.MesinMasuk + "|" + b.MesinPulang;
    }

    static string Beda(List<BarisHarian> a, List<BarisHarian> b)
    {
        if (a.Count != b.Count) { return "jumlah " + a.Count + " vs " + b.Count; }
        Dictionary<string, string> d = new Dictionary<string, string>();
        foreach (BarisHarian x in b) { d[Kunci(x)] = Ringkas(x); }
        foreach (BarisHarian x in a)
        {
            string r;
            if (!d.TryGetValue(Kunci(x), out r)) { return "tidak ada pasangan: " + Kunci(x); }
            if (r != Ringkas(x)) { return Kunci(x) + " beda: " + Ringkas(x) + " vs " + r; }
        }
        return "";
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_polalap_" + Guid.NewGuid().ToString("N"));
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
        DateTime d1 = new DateTime(2026, 11, 1);
        DateTime d3 = new DateTime(2026, 11, 3);
        DateTime d5 = new DateTime(2026, 11, 5);
        DateTime sekarang = new DateTime(2026, 12, 1);
        PolaHris h = PolaDb.BacaRespons(Json());
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            Console.WriteLine("Persiapan data fiktif");
            PolaDb.Simpan(c, h, new DateTime(2026, 11, 30, 10, 0, 0));
            foreach (KeyValuePair<string, string> kv in h.Tautan)
            {
                foreach (PolaItem it in h.Pola)
                {
                    if (it.Nama != kv.Value) { continue; }
                    foreach (PolaBaris b in it.Baris)
                    {
                        Jalankan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('"
                            + kv.Key + "', '" + b.Tanggal + "', '" + b.Shift + "', " + b.Wajib + ", " + b.Works + ", " + b.Libur + ", " + b.Off + ", 'uji')");
                    }
                }
            }
            Tap(c, "M1", "101", "2026-11-01 08:02:00");
            Tap(c, "M1", "101", "2026-11-01 16:05:00");
            Tap(c, "M2", "101", "2026-11-02 08:20:00");
            Tap(c, "M1", "201", "2026-11-01 08:00:00");
            Tap(c, "M2", "201", "2026-11-01 16:00:00");
            Tap(c, "M1", "201", "2026-11-03 07:55:00");
            Tap(c, "M1", "201", "2026-11-03 16:30:00");

            Console.WriteLine("Jalur pola = jalur jadwal_shift");
            Cek("U0", "data uji: jadwal_shift 9, pola_shift 6, pola mencakup rentang",
                Skalar(c, "SELECT COUNT(*) FROM jadwal_shift") == 9 && Skalar(c, "SELECT COUNT(*) FROM pola_shift") == 6
                && PolaDb.Mencakup(c, d1, d3), "");
            List<BarisHarian> lp = LaporanHarian.Muat(c, d1, d3, sekarang, null, true);
            List<BarisHarian> lj = LaporanHarian.Muat(c, d1, d3, sekarang, null, false);
            Cek("U1", "jumlah baris sama (9 dan 9)", lp.Count == 9 && lj.Count == 9, lp.Count + " vs " + lj.Count);
            string beda = Beda(lp, lj);
            Cek("U2", "isi setiap baris sama persis (status, catatan, jam, mesin)", beda.Length == 0, beda);
            HashSet<string> st = new HashSet<string>();
            foreach (BarisHarian b in lp) { st.Add(b.Hasil.Status); }
            string daftar = string.Join(",", new List<string>(st).ToArray());
            Cek("U3", "data uji bervariasi: ada Hadir dan Tidak Lengkap", st.Contains("Hadir") && st.Contains("Tidak Lengkap"), daftar);
            Cek("U4", "JumlahJadwal sama (9 dan 9)", LaporanHarian.JumlahJadwal(c, d1, d3, true) == 9 && LaporanHarian.JumlahJadwal(c, d1, d3, false) == 9, "");
            string bedaM = Beda(LaporanHarian.Muat(c, d1, d3, sekarang, "M1", true), LaporanHarian.Muat(c, d1, d3, sekarang, "M1", false));
            Cek("U5", "filter satu mesin: kedua jalur sama", bedaM.Length == 0, bedaM);

            Console.WriteLine("Fallback dan bukti jalur pola dipakai");
            Jalankan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('101', '2026-11-05', 'Shift A', 1, 1, 0, 0, 'uji')");
            Cek("U6", "rentang melewati salinan pola: kembali ke jadwal_shift (10 baris)",
                !PolaDb.Mencakup(c, d1, d5) && LaporanHarian.Muat(c, d1, d5, sekarang, null, true).Count == 10
                && LaporanHarian.JumlahJadwal(c, d1, d5, true) == 10, "");
            Jalankan(c, "DELETE FROM jadwal_shift WHERE id_mesin = '101' AND tanggal = '2026-11-02'");
            Cek("U7", "pola benar-benar dipakai: lewat pola 9 baris, lewat jadwal_shift 8 baris",
                LaporanHarian.Muat(c, d1, d3, sekarang, null, true).Count == 9 && LaporanHarian.Muat(c, d1, d3, sekarang, null, false).Count == 8, "");
            Jalankan(c, "DELETE FROM salin_pola");
            Cek("U8", "tanpa catatan salinan pola: kembali ke jadwal_shift (8 baris)",
                LaporanHarian.Muat(c, d1, d3, sekarang, null, true).Count == 8, "");
        }
    }
}