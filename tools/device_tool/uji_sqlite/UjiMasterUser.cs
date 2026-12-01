using System;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterUser
{
    static int lulus;
    static int gagal;
    static int baris;

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
    }

    static long Skalar(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
    }

    static void U(SQLiteConnection c, string mesin, string id, string nama, int priv, string kartu)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_mesin (mesin, id_mesin, nama, privilege, aktif, diambil, nomor_kartu) VALUES (@m, @i, @n, @p, 1, '2026-12-01', @k)", c))
        {
            cmd.Parameters.AddWithValue("@m", mesin);
            cmd.Parameters.AddWithValue("@i", id);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@p", priv);
            if (kartu == null) { cmd.Parameters.AddWithValue("@k", DBNull.Value); } else { cmd.Parameters.AddWithValue("@k", kartu); }
            cmd.ExecuteNonQuery();
        }
        baris++;
    }

    static void H(SQLiteConnection c, string dokumen, string nama, string idFinger)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO karyawan_hris (dokumen, nama, id_finger) VALUES (@d, @n, @f)", c))
        {
            cmd.Parameters.AddWithValue("@d", dokumen);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@f", idFinger);
            cmd.ExecuteNonQuery();
        }
    }

    static MasterBaris Cari(MasterLaporan lap, string id)
    {
        foreach (MasterBaris b in lap.Baris)
        {
            if (b.IdMesin == id) { return b; }
        }
        return null;
    }

    static bool Ada(MasterBaris b, string potong)
    {
        if (b == null) { return false; }
        foreach (string s in b.Catatan)
        {
            if (s.IndexOf(potong, StringComparison.OrdinalIgnoreCase) >= 0) { return true; }
        }
        return false;
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_masteruser_" + Guid.NewGuid().ToString("N"));
        try { Uji(Path.Combine(folder, "uji.sqlite")); }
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
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            U(c, "A", "12001", "BUDI", 0, null);
            U(c, "B", "12001", "Budi", 0, "0");
            U(c, "A", "12002", "Muhammad Sarbaini SE", 0, null);
            U(c, "B", "12002", "Muhammad Sarba", 0, null);
            U(c, "A", "12003", "BUDI", 0, null);
            U(c, "B", "12003", "SARI", 0, null);
            U(c, "A", "12004", "DEDI", 0, null);
            U(c, "B", "12004", "DEDI", 14, null);
            U(c, "A", "12005", "EKA", 0, "111");
            U(c, "B", "12005", "EKA", 0, null);
            U(c, "A", "12006", "FARA", 0, "111");
            U(c, "B", "12006", "FARA", 0, "222");
            U(c, "A", "12007", "RINI", 0, null);
            U(c, "A", "12008", "GITA", 0, null);
            U(c, "A", "12009", "", 0, null);
            U(c, "B", "12009", "  ", 0, null);
            U(c, "A", "12010", "", 0, null);
            U(c, "B", "12010", "ANI", 0, null);
            U(c, "A", "9869", "ANDI", 0, null);
            U(c, "A", "9990", "BAYU", 0, null);
            U(c, "A", "99901", "UJI", 0, null);
            U(c, "A", "WPH-24060", "LAMA", 0, null);
            H(c, "EMP-1", "Budi", "12001");
            H(c, "EMP-7A", "Rini A", "12007");
            H(c, "EMP-7B", "Rini B", "12007");
            H(c, "EMP-13", "Zed", "13000");

            MasterLaporan lap = MasterUser.Hitung(c);

            Cek("H1", "ringkasan dasar: 16 ID berbeda tidak, 14 ID, 12 calon master, 1 ID uji, 1 bukan angka",
                lap.BarisUserMesin == baris && lap.IdBerbeda == 14 && lap.Baris.Count == 12
                && lap.IdUji.Count == 1 && lap.IdUji[0] == "99901"
                && lap.BukanAngka.Count == 1 && lap.BukanAngka[0].StartsWith("WPH-24060"),
                lap.BarisUserMesin + "/" + lap.IdBerbeda + "/" + lap.Baris.Count);

            MasterBaris b1 = Cari(lap, "12001");
            Cek("H2", "12001: nama beda huruf besar/kecil dianggap sama, siap, 2 mesin, dokumen terisi, kartu 0 diabaikan",
                b1 != null && b1.Status == "siap" && string.Equals(b1.Nama, "BUDI", StringComparison.OrdinalIgnoreCase)
                && b1.JumlahMesin == 2 && b1.Dokumen == "EMP-1" && b1.NomorKartu == null, "");

            MasterBaris b2 = Cari(lap, "12002");
            Cek("H3", "12002: nama terpotong, dipakai yang terpanjang, siap",
                b2 != null && b2.Status == "siap" && b2.Nama == "Muhammad Sarbaini SE" && Ada(b2, "terpotong"), "");

            MasterBaris b3 = Cari(lap, "12003");
            Cek("H4", "12003: nama berbeda jadi konflik dengan 2 varian",
                b3 != null && b3.Status == "konflik" && b3.Nama != null && b3.Varian.Count == 2, "");

            MasterBaris b4 = Cari(lap, "12004");
            Cek("H5", "12004: privilege berbeda jadi konflik, usulan terendah 0",
                b4 != null && b4.Status == "konflik" && b4.Privilege.HasValue && b4.Privilege.Value == 0 && Ada(b4, "privilege"), "");

            MasterBaris b5 = Cari(lap, "12005");
            MasterBaris b6 = Cari(lap, "12006");
            Cek("H6", "kartu: sebagian mesin saja diambil (siap); kartu berbeda jadi konflik",
                b5 != null && b5.Status == "siap" && b5.NomorKartu == "111"
                && b6 != null && b6.Status == "konflik" && Ada(b6, "kartu"), "");

            MasterBaris b7 = Cari(lap, "12007");
            Cek("H7", "12007: id_finger dipakai 2 dokumen HRIS jadi konflik, dokumen tidak diisi",
                b7 != null && b7.Status == "konflik" && b7.Dokumen == null, "");

            MasterBaris b9 = Cari(lap, "12009");
            MasterBaris b10 = Cari(lap, "12010");
            Cek("H8", "tanpa nama sama sekali jadi konflik; nama kosong di satu mesin tidak menghalangi",
                b9 != null && b9.Status == "konflik" && b10 != null && b10.Status == "siap" && b10.Nama == "ANI", "");

            Cek("H9", "ID 9869 dan 9990 tetap calon master (bukan ID uji)",
                Cari(lap, "9869") != null && Cari(lap, "9990") != null && Cari(lap, "9990").Status == "siap", "");

            Cek("H10", "hitungan: 7 siap, 5 konflik (nama 2, privilege 1, kartu 1, HRIS 1), 10 tanpa HRIS, 1 HRIS tanpa mesin",
                lap.Siap == 7 && lap.Konflik == 5 && lap.KonflikNama == 2 && lap.KonflikPrivilege == 1
                && lap.KonflikKartu == 1 && lap.KonflikHris == 1 && lap.TanpaHris == 10 && lap.HrisTanpaMesin == 1,
                lap.Siap + "/" + lap.Konflik + "/" + lap.KonflikNama + "/" + lap.KonflikPrivilege + "/" + lap.KonflikKartu + "/" + lap.KonflikHris + "/" + lap.TanpaHris + "/" + lap.HrisTanpaMesin);

            Cek("H11", "tidak menulis: user_master kosong, user_mesin tidak berubah",
                Skalar(c, "SELECT COUNT(*) FROM user_master") == 0
                && Skalar(c, "SELECT COUNT(*) FROM user_mesin") == baris, "");
        }
    }
}