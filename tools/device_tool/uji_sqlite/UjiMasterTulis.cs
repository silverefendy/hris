using System;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterTulis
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

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_mastertulis_" + Guid.NewGuid().ToString("N"));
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
            U(c, "A", "20001", "ANA", 0);
            U(c, "B", "20001", "ANA", 0);
            U(c, "A", "20002", "SITI", 0);
            U(c, "B", "20002", "SITA", 0);
            U(c, "A", "20003", "", 0);
            U(c, "A", "20004", "IRA", 3);
            U(c, "B", "20004", "IRA", 3);
            U(c, "C", "20004", "IRA", 0);
            U(c, "A", "20005", "TONO", 0);
            U(c, "A", "20006", "UDIN", 0);
            U(c, "A", "20007", "WATI", 0);
            U(c, "A", "99901", "UJI", 0);
            U(c, "A", "WPH-24060", "LAMA", 0);
            H(c, "EMP-A", "Ana", "20001");

            HasilTulisMaster h1 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), false);
            Cek("T1", "pratinjau: 7 calon, 5 draf, 2 konflik, tidak menulis",
                h1.Calon == 7 && h1.Ditambah == 7 && h1.Draf == 5 && h1.Konflik == 2 && !h1.Ditulis
                && Skalar(c, "SELECT COUNT(*) FROM user_master") == 0,
                h1.Calon + "/" + h1.Ditambah + "/" + h1.Draf + "/" + h1.Konflik);

            HasilTulisMaster h2 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T2", "tulis: 7 baris ditambah, status siap jadi draf, konflik tetap konflik, dokumen dan sumber terisi",
                h2.Ditambah == 7 && Skalar(c, "SELECT COUNT(*) FROM user_master") == 7
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '20001'") == "draf"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '20002'") == "konflik"
                && TeksSql(c, "SELECT dokumen_hris FROM user_master WHERE id_mesin = '20001'") == "EMP-A"
                && TeksSql(c, "SELECT sumber FROM user_master WHERE id_mesin = '20001'") == "mesin", "");

            Cek("T3", "privilege 3,3,0 tersimpan 3 berstatus konflik; nama kosong tersimpan NULL berstatus draf",
                TeksSql(c, "SELECT privilege FROM user_master WHERE id_mesin = '20004'") == "3"
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '20004'") == "konflik"
                && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '20003'") == null
                && TeksSql(c, "SELECT status FROM user_master WHERE id_mesin = '20003'") == "draf", "");

            Cek("T4", "ID uji dan ID bukan angka tidak ditulis",
                Skalar(c, "SELECT COUNT(*) FROM user_master WHERE id_mesin IN ('99901', 'WPH-24060')") == 0, "");

            HasilTulisMaster h3 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T5", "dijalankan ulang: tidak ada perubahan (7 tanpa perubahan)",
                h3.Ditambah == 0 && h3.Diperbarui == 0 && h3.TanpaPerubahan == 7 && h3.Dilewati == 0,
                h3.Ditambah + "/" + h3.Diperbarui + "/" + h3.TanpaPerubahan + "/" + h3.Dilewati);

            Jalan(c, "UPDATE user_master SET status = 'dikonfirmasi', nama_mesin = 'MANUAL' WHERE id_mesin = '20007'");
            Jalan(c, "UPDATE user_mesin SET nama = 'WATI BARU' WHERE id_mesin = '20007'");
            HasilTulisMaster h4 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T6", "baris dikonfirmasi tidak ditimpa (dilewati 1, nama tetap MANUAL)",
                h4.Dilewati == 1 && h4.Diperbarui == 0 && h4.Ditambah == 0 && h4.TanpaPerubahan == 6
                && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '20007'") == "MANUAL",
                h4.Dilewati + "/" + h4.Diperbarui + "/" + h4.TanpaPerubahan);

            Jalan(c, "UPDATE user_mesin SET nama = 'TONI' WHERE id_mesin = '20005'");
            HasilTulisMaster h5 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T7", "perubahan data pada baris draf diperbarui (1 diperbarui, nama TONI)",
                h5.Diperbarui == 1 && h5.Dilewati == 1
                && TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '20005'") == "TONI",
                h5.Diperbarui + "/" + h5.Dilewati);

            Jalan(c, "DELETE FROM user_mesin WHERE id_mesin = '20006'");
            MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T8", "ID yang hilang dari snapshot tidak dihapus dari user_master",
                TeksSql(c, "SELECT nama_mesin FROM user_master WHERE id_mesin = '20006'") == "UDIN", "");

            U(c, "A", "20008", "NUR", 0);
            HasilTulisMaster h6 = MasterTulis.Terapkan(c, MasterUser.Hitung(c), true);
            Cek("T9", "ID baru di snapshot ditambah (1 ditambah, total 8 baris)",
                h6.Ditambah == 1 && Skalar(c, "SELECT COUNT(*) FROM user_master") == 8,
                h6.Ditambah + "/" + Skalar(c, "SELECT COUNT(*) FROM user_master"));
        }
    }
}