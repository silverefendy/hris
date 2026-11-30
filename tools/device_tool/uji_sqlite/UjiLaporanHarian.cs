using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using HrisDeviceTool.Data;

// Uji laporan harian (HitungHarian + LaporanHarian). Data fiktif, database sementara. Tidak menyentuh mesin.
public static class UjiLaporanHarian
{
    static int ok, gagal;

    static DateTime T(string s)
    {
        return DateTime.ParseExact(s, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    static List<DateTime> Tap(params string[] s)
    {
        List<DateTime> l = new List<DateTime>();
        foreach (string x in s) { l.Add(T(x)); }
        l.Sort();
        return l;
    }

    static void Cek(string nama, bool benar, string rinci)
    {
        if (benar) { ok++; Console.WriteLine("  OK    " + nama); }
        else { gagal++; Console.WriteLine("  GAGAL " + nama + "   -> " + rinci); }
    }

    static string R(HasilHari h)
    {
        return "status=" + h.Status + " telat=" + h.Telat + " cepat=" + h.PulangCepat + " lembur=" + h.Lembur
            + " tap=" + h.JumlahTap + " masuk=" + h.AdaMasuk + " pulang=" + h.AdaPulang + " catatan=[" + h.Catatan + "]";
    }

    static AturanShift Kantor()
    {
        AturanShift a = new AturanShift();
        a.Nama = "Kantor Senin-Kamis"; a.Mulai = "08:00:00"; a.Selesai = "17:00:00"; a.LewatTengahMalam = 0;
        a.Durasi = 540; a.Istirahat = 60; a.ToleransiTelat = 0; a.ToleransiPulang = 0;
        a.JendelaSebelum = 120; a.BatasTelat = 240; a.JendelaSesudah = 240; a.MinPulang = 60; a.LemburMin = 30;
        return a;
    }

    static AturanShift Malam()
    {
        AturanShift a = new AturanShift();
        a.Nama = "Security Malam"; a.Mulai = "20:00:00"; a.Selesai = "08:00:00"; a.LewatTengahMalam = 1;
        a.Durasi = 720; a.Istirahat = 0; a.ToleransiTelat = 0; a.ToleransiPulang = 0;
        a.JendelaSebelum = 120; a.BatasTelat = 240; a.JendelaSesudah = 240; a.MinPulang = 60; a.LemburMin = 30;
        return a;
    }

    static JadwalBaris Baris(string id, string tgl, string shift, int wajib, int works, int libur, int off)
    {
        JadwalBaris b = new JadwalBaris();
        b.Id = id; b.Tanggal = tgl; b.Shift = shift; b.Wajib = wajib; b.Works = works; b.Libur = libur; b.Off = off; b.Sumber = "uji";
        return b;
    }

    static readonly DateTime Lewat = new DateTime(2026, 11, 30, 9, 0, 0);
    static readonly DateTime Hari = new DateTime(2026, 11, 26);

    static HasilHari Kantor(List<DateTime> tap, DateTime sekarang)
    {
        return HitungHarian.Hari(Kantor(), Baris("1001", "2026-11-26", "Kantor Senin-Kamis", 1, 1, 0, 0), Hari, tap, sekarang);
    }

    static HasilHari Malam(List<DateTime> tap, DateTime sekarang)
    {
        return HitungHarian.Hari(Malam(), Baris("2001", "2026-11-26", "Security Malam", 1, 1, 0, 0), Hari, tap, sekarang);
    }

    static void UjiKantor()
    {
        Console.WriteLine("Shift kantor");
        HasilHari h = Kantor(Tap("2026-11-26 07:55:10", "2026-11-26 17:05:00"), Lewat);
        Cek("A1 hadir normal", h.Status == "Hadir" && h.Telat == 0 && h.PulangCepat == 0 && h.Lembur == 0 && h.JumlahTap == 2, R(h));
        h = Kantor(Tap("2026-11-26 08:12:59", "2026-11-26 17:00:00"), Lewat);
        Cek("A2 telat 12 menit (detik dibuang)", h.Status == "Hadir" && h.Telat == 12, R(h));
        h = Kantor(Tap("2026-11-26 07:59:00", "2026-11-26 16:30:30"), Lewat);
        Cek("A3 pulang cepat 30 menit", h.Status == "Hadir" && h.PulangCepat == 30 && h.Telat == 0, R(h));
        h = Kantor(Tap("2026-11-26 07:50:00", "2026-11-26 18:10:00"), Lewat);
        Cek("A4 lembur 60 menit (kelipatan 30)", h.Status == "Hadir" && h.Lembur == 60, R(h));
        h = Kantor(Tap("2026-11-26 07:58:00"), Lewat);
        Cek("A5 hanya masuk, hari sudah lewat", h.Status == "Tidak Lengkap" && h.Catatan.IndexOf("hanya masuk") >= 0, R(h));
        h = Kantor(Tap("2026-11-26 07:58:00"), T("2026-11-26 12:00:00"));
        Cek("A6 hanya masuk, jendela pulang berjalan", h.Status == "Belum selesai" && h.Catatan.IndexOf("Jendela pulang") >= 0, R(h));
        h = Kantor(Tap(), Lewat);
        Cek("A7 tanpa tap, hari sudah lewat", h.Status == "Tidak Hadir", R(h));
        h = Kantor(Tap(), T("2026-11-26 05:00:00"));
        Cek("A7b tanpa tap, hari belum dimulai", h.Status == "Belum selesai" && h.Catatan.IndexOf("belum dimulai") >= 0, R(h));
        h = Kantor(Tap(), T("2026-11-26 07:00:00"));
        Cek("A7c tanpa tap, menunggu tap masuk", h.Status == "Belum selesai" && h.Catatan.IndexOf("Menunggu tap masuk") >= 0, R(h));
        h = HitungHarian.Hari(Kantor(), Baris("1001", "2026-11-26", "Kantor Senin-Kamis", 0, 1, 0, 0), Hari, Tap(), Lewat);
        Cek("A8 hari tidak wajib tanpa tap = Libur", h.Status == "Libur", R(h));
        h = HitungHarian.Hari(Kantor(), Baris("1001", "2026-11-26", "Kantor Senin-Kamis", 1, 0, 1, 0), Hari, Tap("2026-11-26 09:00:00", "2026-11-26 15:00:00"), Lewat);
        Cek("A9 hari libur dengan 2 tap", h.Status == "Libur" && h.JumlahTap == 2 && h.Catatan.IndexOf("Ada 2 tap") >= 0, R(h));
        h = HitungHarian.Hari(null, null, Hari, Tap(), Lewat);
        Cek("A10a tanpa baris jadwal", h.Status == "Tidak Terjadwal", R(h));
        h = HitungHarian.Hari(null, Baris("1001", "2026-11-26", "", 0, 0, 0, 1), Hari, Tap(), Lewat);
        Cek("A10b hari off", h.Status == "Libur", R(h));
        h = HitungHarian.Hari(null, Baris("1001", "2026-11-26", "", 0, 0, 1, 0), Hari, Tap(), Lewat);
        Cek("A10c hari libur tanpa shift", h.Status == "Libur", R(h));
        h = HitungHarian.Hari(null, Baris("1001", "2026-11-26", "Shift Hilang", 1, 1, 0, 0), Hari, Tap(), Lewat);
        Cek("A11 aturan shift tidak ada di salinan", h.Status == "Tidak Terjadwal" && h.Catatan.IndexOf("tidak ada di salinan") >= 0, R(h));
        h = Kantor(Tap("2026-11-26 12:30:00"), Lewat);
        Cek("A12 hanya tap setelah batas telat = pulang saja", h.Status == "Tidak Lengkap" && !h.AdaMasuk && h.AdaPulang && h.Catatan.IndexOf("hanya pulang") >= 0, R(h));
        h = Kantor(Tap("2026-11-26 07:58:00", "2026-11-26 07:59:00", "2026-11-26 17:01:00", "2026-11-26 17:02:00"), Lewat);
        Cek("A13 tap ganda dalam gerombolan tidak ditandai", h.Status == "Hadir" && h.Catatan.Length == 0 && h.JumlahTap == 4, R(h));
        h = Kantor(Tap("2026-11-26 08:00:00", "2026-11-26 08:30:00"), Lewat);
        Cek("A14 tap sebelum jarak minimal bukan pulang", h.Status == "Tidak Lengkap" && h.Catatan.IndexOf("1 punch diabaikan") >= 0, R(h));
        h = Kantor(Tap("2026-11-26 05:00:00", "2026-11-26 07:58:00", "2026-11-26 17:00:00"), Lewat);
        Cek("A15 tap di luar jendela dicatat", h.Status == "Hadir" && h.JumlahTap == 2 && h.Catatan.IndexOf("1 punch di luar jendela") >= 0, R(h));
    }

    static void UjiMalam()
    {
        Console.WriteLine("Security Malam (lewat tengah malam)");
        HasilHari h = Malam(Tap("2026-11-26 19:58:00", "2026-11-27 08:03:00"), Lewat);
        Cek("B1 hadir normal lintas tengah malam", h.Status == "Hadir" && h.Telat == 0 && h.PulangCepat == 0 && h.Lembur == 0
            && h.Masuk == T("2026-11-26 19:58:00") && h.Pulang == T("2026-11-27 08:03:00"), R(h));
        h = Malam(Tap("2026-11-26 20:20:40", "2026-11-27 07:30:00"), Lewat);
        Cek("B2 telat 20 dan pulang cepat 30", h.Status == "Hadir" && h.Telat == 20 && h.PulangCepat == 30, R(h));
        h = Malam(Tap("2026-11-27 07:00:00"), Lewat);
        Cek("B3 pulang tanpa masuk", h.Status == "Tidak Lengkap" && !h.AdaMasuk && h.AdaPulang, R(h));
        h = Malam(Tap("2026-11-27 19:59:00", "2026-11-28 08:01:00"), Lewat);
        Cek("B4 tap shift berikutnya tidak dipakai", h.Status == "Tidak Hadir" && h.JumlahTap == 0, R(h));
        h = Malam(Tap("2026-11-27 13:00:00"), Lewat);
        Cek("B5 tap di luar jendela dicatat", h.Status == "Tidak Hadir" && h.Catatan.IndexOf("1 punch di luar jendela") >= 0, R(h));
        h = Malam(Tap("2026-11-26 19:58:00"), T("2026-11-27 03:00:00"));
        Cek("B6 shift malam masih berjalan", h.Status == "Belum selesai", R(h));
    }

    static void UjiDatabase()
    {
        Console.WriteLine("Pembaca database");
        string berkas = Path.Combine(Path.GetTempPath(), "uji_harian_" + Guid.NewGuid().ToString("N") + ".sqlite");
        try
        {
            using (SQLiteConnection c = HdtDatabase.Buka(berkas))
            {
                AturanShift a = Kantor();
                Jalan(c, "INSERT INTO aturan_shift (nama, mulai, selesai, lewat_tengah_malam, durasi, istirahat, toleransi_telat, toleransi_pulang, jendela_sebelum, batas_telat, jendela_sesudah, min_pulang, lembur_min) VALUES ('" +
                    a.Nama + "', '" + a.Mulai + "', '" + a.Selesai + "', 0, " + a.Durasi + ", " + a.Istirahat + ", 0, 0, " + a.JendelaSebelum + ", " + a.BatasTelat + ", " + a.JendelaSesudah + ", " + a.MinPulang + ", " + a.LemburMin + ")");
                Jalan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('1001', '2026-11-26', 'Kantor Senin-Kamis', 1, 1, 0, 0, 'Jadwal Mingguan')");
                Jalan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('1002', '2026-11-26', 'Kantor Senin-Kamis', 1, 1, 0, 0, 'Jadwal Mingguan')");
                Jalan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('1003', '2026-11-26', '', 0, 0, 1, 0, 'Jadwal Mingguan')");
                Jalan(c, "INSERT INTO jadwal_shift (id_mesin, tanggal, shift, wajib, works, libur, off, sumber) VALUES ('1001', '2026-12-30', 'Kantor Senin-Kamis', 1, 1, 0, 0, 'Jadwal Mingguan')");
                Jalan(c, "INSERT INTO log_absensi (mesin, id_mesin, waktu, verifikasi, status, workcode, diambil) VALUES ('M1', '1001', '2026-11-26 07:55:00', 1, 0, 0, 'x')");
                Jalan(c, "INSERT INTO log_absensi (mesin, id_mesin, waktu, verifikasi, status, workcode, diambil) VALUES ('M2', '1001', '2026-11-26 07:55:00', 1, 0, 0, 'x')");
                Jalan(c, "INSERT INTO log_absensi (mesin, id_mesin, waktu, verifikasi, status, workcode, diambil) VALUES ('M1', '1001', '2026-11-26 17:05:00', 15, 0, 0, 'x')");
                Jalan(c, "INSERT INTO log_absensi (mesin, id_mesin, waktu, verifikasi, status, workcode, diambil) VALUES ('M1', '9999', '2026-11-26 08:00:00', 1, 0, 0, 'x')");

                List<BarisHarian> hasil = LaporanHarian.Muat(c, new DateTime(2026, 11, 26), new DateTime(2026, 11, 26), Lewat);
                Cek("D1 tiga baris jadwal pada rentang", hasil.Count == 3, "jumlah=" + hasil.Count);
                BarisHarian b1 = Cari(hasil, "1001");
                Cek("D2 tap sama di dua mesin dihitung satu", b1 != null && b1.Hasil.Status == "Hadir" && b1.Hasil.JumlahTap == 2, b1 == null ? "tidak ada" : R(b1.Hasil));
                BarisHarian b2 = Cari(hasil, "1002");
                Cek("D3 tanpa tap = Tidak Hadir", b2 != null && b2.Hasil.Status == "Tidak Hadir", b2 == null ? "tidak ada" : R(b2.Hasil));
                BarisHarian b3 = Cari(hasil, "1003");
                Cek("D4 hari libur = Libur", b3 != null && b3.Hasil.Status == "Libur", b3 == null ? "tidak ada" : R(b3.Hasil));
                Cek("D5 ID di luar jadwal tidak muncul", Cari(hasil, "9999") == null, "ID 9999 muncul");
                Cek("D7 kolom mesin masuk (tap di dua mesin) dan pulang", b1 != null && b1.MesinMasuk.IndexOf("M1") >= 0 && b1.MesinMasuk.IndexOf("M2") >= 0 && b1.MesinPulang == "M1",
                    b1 == null ? "tidak ada" : "masuk=[" + b1.MesinMasuk + "] pulang=[" + b1.MesinPulang + "]");
                List<BarisHarian> satu = LaporanHarian.Muat(c, new DateTime(2026, 11, 26), new DateTime(2026, 11, 26), Lewat, "M2");
                BarisHarian s1 = Cari(satu, "1001");
                Cek("D8 filter satu mesin: hanya tap mesin itu dihitung", s1 != null && s1.Hasil.Status == "Tidak Lengkap" && s1.Hasil.JumlahTap == 1 && s1.MesinMasuk == "M2",
                    s1 == null ? "tidak ada" : R(s1.Hasil) + " masuk=[" + s1.MesinMasuk + "]");
                long n = LaporanHarian.JumlahJadwal(c, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
                Cek("D6 jumlah jadwal rentang November", n == 3, "n=" + n);
            }
        }
        finally
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { File.Delete(berkas); } catch (Exception) { }
        }
    }

    static BarisHarian Cari(List<BarisHarian> l, string id)
    {
        foreach (BarisHarian b in l) { if (b.Id == id) { return b; } }
        return null;
    }

    static void Jalan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    public static int Main()
    {
        UjiKantor();
        UjiMalam();
        UjiDatabase();
        Console.WriteLine();
        Console.WriteLine("Hasil: " + ok + " lulus, " + gagal + " gagal");
        return gagal == 0 ? 0 : 1;
    }
}
