using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterUbah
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

    static void U(SQLiteConnection c, string mesin, string id, string nama, int priv)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_mesin (mesin, id_mesin, nama, privilege, aktif, diambil) VALUES (@m, @i, @n, @p, 1, '2026-12-01')", c))
        {
            cmd.Parameters.AddWithValue("@m", mesin);
            cmd.Parameters.AddWithValue("@i", id);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@p", priv);
            cmd.ExecuteNonQuery();
        }
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_masterubah_" + Guid.NewGuid().ToString("N"));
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
        string P = "uji@pc";
        string R = "manager";
        using (SQLiteConnection c = HdtDatabase.Buka(berkas))
        {
            U(c, "A", "30001", "SITI", 0);
            U(c, "B", "30001", "SITA", 0);
            U(c, "A", "30002", "", 0);
            U(c, "A", "30003", "ADI", 3);
            U(c, "B", "30003", "ADI", 0);
            U(c, "C", "30003", "ADI", 3);
            U(c, "A", "30004", "RIA", 0);
            MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);

            long log0 = Skalar(c, "SELECT COUNT(*) FROM master_log");
            string h1 = MasterUbah.UbahNama(c, "30002", "  Rini   Wati  ", P, R);
            Cek("B1", "ubah nama baris draf: nama dirapikan, status manual, 2 baris log (nama dan status)",
                h1 == "" && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '30002'") == "Rini Wati"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30002'") == "manual"
                && Skalar(c, "SELECT COUNT(*) FROM master_log WHERE id_mesin = '30002'") == 2 && log0 == 0, h1);

            Cek("B2", "log memuat pengguna, peran, nilai lama dan baru",
                TeksSql(c, "SELECT pengguna FROM master_log WHERE id_mesin = '30002' AND kolom = 'nama_mesin'") == P
                && TeksSql(c, "SELECT peran FROM master_log WHERE id_mesin = '30002' AND kolom = 'nama_mesin'") == R
                && TeksSql(c, "SELECT nilai_lama FROM master_log WHERE id_mesin = '30002' AND kolom = 'nama_mesin'") == null
                && TeksSql(c, "SELECT nilai_baru FROM master_log WHERE id_mesin = '30002' AND kolom = 'nama_mesin'") == "Rini Wati"
                && TeksSql(c, "SELECT nilai_baru FROM master_log WHERE id_mesin = '30002' AND kolom = 'status'") == "manual", "");

            string h3 = MasterUbah.UbahNama(c, "30001", "X", P, R);
            Cek("B3", "ubah nama baris konflik ditolak, tidak ada yang berubah",
                h3.Length > 0 && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30001'") == "konflik"
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == 2, h3);

            string h4 = MasterUbah.Selesaikan(c, "30001", "SITA", 0, P, R);
            Cek("B4", "selesaikan konflik nama: nama SITA, status dikonfirmasi, 2 baris log baru (nama dan status)",
                h4 == "" && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '30001'") == "SITA"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30001'") == "dikonfirmasi"
                && Skalar(c, "SELECT COUNT(*) FROM master_log WHERE id_mesin = '30001'") == 2, h4);

            string h5 = MasterUbah.Selesaikan(c, "30003", "ADI", 0, P, R);
            Cek("B5", "selesaikan konflik privilege 3 menjadi 0: log privilege lama 3 baru 0, status dikonfirmasi",
                h5 == "" && TeksSql(c, "SELECT privilege FROM user_master WHERE id_mesin = '30003'") == "0"
                && TeksSql(c, "SELECT nilai_lama FROM master_log WHERE id_mesin = '30003' AND kolom = 'privilege'") == "3"
                && TeksSql(c, "SELECT nilai_baru FROM master_log WHERE id_mesin = '30003' AND kolom = 'privilege'") == "0"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30003'") == "dikonfirmasi"
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == 6, h5);

            Jalan(c, "UPDATE user_mesin SET nama = 'RIA BARU' WHERE id_mesin = '30004'");
            HasilTulisMaster t = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("B6", "tulis ulang tidak menimpa baris manual dan dikonfirmasi (3 dilewati), baris draf diperbarui (1), log tidak bertambah",
                t.Dilewati == 3 && t.Diperbarui == 1 && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '30002'") == "Rini Wati"
                && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '30001'") == "SITA"
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == 6,
                t.Dilewati + "/" + t.Diperbarui);

            string h7 = MasterUbah.Nonaktifkan(c, "30004", P, R);
            string h7b = MasterUbah.UbahNama(c, "30004", "Z", P, R);
            string h7c = MasterUbah.Nonaktifkan(c, "30004", P, R);
            Cek("B7", "nonaktifkan: status nonaktif, ubah nama dan nonaktifkan ulang ditolak, 1 baris log",
                h7 == "" && h7b.Length > 0 && h7c.Length > 0
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30004'") == "nonaktif"
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == 7, h7b);

            string h8 = MasterUbah.Aktifkan(c, "30004", P, R);
            string h8b = MasterUbah.Aktifkan(c, "30002", P, R);
            Cek("B8", "aktifkan: kembali draf; aktifkan baris yang tidak nonaktif ditolak; total log 8",
                h8 == "" && h8b.Length > 0 && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '30004'") == "draf"
                && Skalar(c, "SELECT COUNT(*) FROM master_log") == 8, h8b);

            string v1 = MasterUbah.UbahNama(c, "30004", "   ", P, R);
            string v2 = MasterUbah.UbahNama(c, "30004", new string('A', MasterUbah.MaksNama + 1), P, R);
            string v3 = MasterUbah.Selesaikan(c, "30003", "ADI", 99, P, R);
            string v4 = MasterUbah.UbahNama(c, "99999", "Q", P, R);
            Cek("B9", "validasi: nama kosong, nama terlalu panjang, privilege 99, ID tidak ada semuanya ditolak tanpa mengubah log",
                v1.Length > 0 && v2.Length > 0 && v3.Length > 0 && v4.Length > 0 && Skalar(c, "SELECT COUNT(*) FROM master_log") == 8, "");

            List<MesinMaster> r = MasterUbah.RincianMesin(c, "30003");
            int tiga = 0;
            foreach (MesinMaster m in r) { if (m.Privilege.HasValue && m.Privilege.Value == 3) { tiga++; } }
            Cek("B10", "rincian per mesin: 3 mesin untuk ID 30003, 2 di antaranya privilege 3 (snapshot tidak berubah)",
                r.Count == 3 && tiga == 2, r.Count + "/" + tiga);
        }
    }
}