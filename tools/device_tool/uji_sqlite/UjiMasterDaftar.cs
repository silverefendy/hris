using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterDaftar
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

    static BarisMaster Cari(List<BarisMaster> l, string id)
    {
        foreach (BarisMaster b in l) { if (b.Id == id) { return b; } }
        return null;
    }

    static int Hitung(List<BarisMaster> l, SaringMaster s, string cari)
    {
        int n = 0;
        foreach (BarisMaster b in l) { if (DaftarMaster.Cocok(b, s, cari)) { n++; } }
        return n;
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_masterdaftar_" + Guid.NewGuid().ToString("N"));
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
            U(c, "A", "900", "ANA, SRI", 0, "999888777");
            U(c, "A", "20001", "BUDI", 0, null);
            U(c, "B", "20001", "BUDI", 3, null);
            U(c, "A", "20002", "SITI", 0, null);
            U(c, "B", "20002", "SITA", 0, null);
            U(c, "A", "20003", "", 0, null);
            H(c, "EMP-1", "Budi", "20001");
            MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);

            List<BarisMaster> l = DaftarMaster.Muat(c);

            Cek("N1", "skema terbaru v9: tabel master_log ada dan kosong",
                HdtDatabase.VersiSkema >= 9 && Skalar(c, "PRAGMA user_version") == HdtDatabase.VersiSkema && Skalar(c, "SELECT COUNT(*) FROM master_log") == 0, "");

            Cek("N2", "Muat: 4 baris, urut angka (900 sebelum 20001)",
                l.Count == 4 && l[0].Id == "900" && l[1].Id == "20001" && l[3].Id == "20003",
                l.Count + (l.Count > 0 ? "/" + l[0].Id : ""));

            BarisMaster b2 = Cari(l, "20002");
            BarisMaster b1 = Cari(l, "20001");
            Cek("N3", "catatan dan jumlah mesin dari penyusunan: 20002 konflik typo, 20001 dua mesin",
                b2 != null && b2.Status == "konflik" && b2.Catatan.IndexOf("typo", StringComparison.OrdinalIgnoreCase) >= 0
                && b1 != null && b1.JumlahMesin == 2 && b1.Dokumen == "EMP-1", "");

            Cek("N4", "saringan: semua 4, draf 2, konflik 2, belum ada di HRIS 3, nama kosong 1",
                Hitung(l, SaringMaster.Semua, "") == 4 && Hitung(l, SaringMaster.Draf, "") == 2 && Hitung(l, SaringMaster.Konflik, "") == 2
                && Hitung(l, SaringMaster.BelumDiHris, "") == 3 && Hitung(l, SaringMaster.NamaKosong, "") == 1, "");

            Cek("N5", "cari: 'sri' cocok nama (1), 'EMP' cocok dokumen (1), 'zzz' tidak ada (0)",
                Hitung(l, SaringMaster.Semua, "sri") == 1 && Hitung(l, SaringMaster.Semua, "EMP") == 1 && Hitung(l, SaringMaster.Semua, "zzz") == 0, "");

            string csv = DaftarMaster.Csv(l);
            string[] baris = csv.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            Cek("N6", "CSV: 1 judul + 4 baris, nama berkoma diberi tanda kutip, nomor kartu tidak ikut",
                baris.Length == 5 && csv.Contains("\"ANA, SRI\"") && !csv.Contains("999888777"), baris.Length.ToString());

            Cek("N7", "nama privilege dan privilege 20001 (0 vs 3 seri = 0, konflik)",
                DaftarMaster.NamaPrivilege(3) == "Super admin" && DaftarMaster.NamaPrivilege(0) == "User" && DaftarMaster.NamaPrivilege(null) == ""
                && b1 != null && b1.Privilege.HasValue && b1.Privilege.Value == 0 && b1.Status == "konflik", "");
        }
    }
}