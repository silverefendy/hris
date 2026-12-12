using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiMasterKonfirmasi
{
    static int lulus;
    static int gagal;

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
    }

    static string Teks(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
        {
            object o = cmd.ExecuteScalar();
            if (o == null || o == DBNull.Value) { return ""; }
            return Convert.ToString(o);
        }
    }

    static void Baris(SQLiteConnection c, string id, string nama, int priv, string status)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_master (id_mesin, nama_mesin, privilege, status, sumber, dibuat, diubah) VALUES (@i, @n, @p, @s, 'uji', '2026-12-01', '2026-12-01')", c))
        {
            cmd.Parameters.AddWithValue("@i", id);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@p", priv);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.ExecuteNonQuery();
        }
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_masterkonfirmasi_" + Guid.NewGuid().ToString("N"));
        try { Directory.CreateDirectory(folder); Uji(Path.Combine(folder, "uji.sqlite")); }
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
            Baris(c, "11", "Satu  Uji", 0, "draf");
            Baris(c, "12", "Dua", 0, "manual");
            Baris(c, "13", "Tiga", 0, "konflik");
            Baris(c, "14", "", 0, "draf");
            Baris(c, "15", "Lima", 3, "draf");
            Baris(c, "16", "Enam", 0, "dikonfirmasi");
            Baris(c, "17", "Tujuh", 0, "nonaktif");
            Baris(c, "20", "Dua Puluh", 0, "draf");

            List<string> lewat = new List<string>();
            int ok;
            string g = MasterUbah.KonfirmasiBanyak(c, new List<string> { "11", "12", "13", "14", "15", "16", "17", "999", "11" }, "uji@pc", "manager", lewat, out ok);
            Cek("K1", "dua ID sah dikonfirmasi, ID dobel dihitung sekali", g == "" && ok == 2, "berhasil " + ok + ", galat [" + g + "]");
            Cek("K2", "enam ID ditolak dengan alasan (konflik, nama kosong, privilege, sudah, nonaktif, tidak ada)", lewat.Count == 6, "dilewati " + lewat.Count);
            Cek("K3", "ID 11 dan 12 berstatus dikonfirmasi", Teks(c, "select status from user_master where id_mesin='11'") == "dikonfirmasi" && Teks(c, "select status from user_master where id_mesin='12'") == "dikonfirmasi", "");
            Cek("K4", "nama dan privilege ID 11 tidak berubah (spasi ganda tetap apa adanya)", Teks(c, "select nama_mesin from user_master where id_mesin='11'") == "Satu  Uji" && Teks(c, "select privilege from user_master where id_mesin='11'") == "0", "");
            Cek("K5", "konflik, nama kosong, privilege 3, nonaktif tidak berubah",
                Teks(c, "select status from user_master where id_mesin='13'") == "konflik"
                && Teks(c, "select status from user_master where id_mesin='14'") == "draf"
                && Teks(c, "select status from user_master where id_mesin='15'") == "draf"
                && Teks(c, "select status from user_master where id_mesin='17'") == "nonaktif", "");
            Cek("K6", "jejak: tepat satu catatan status untuk ID 11 dengan keterangan konfirmasi",
                Teks(c, "select count(*) from master_log where id_mesin='11'") == "1"
                && Teks(c, "select kolom from master_log where id_mesin='11'") == "status"
                && Teks(c, "select catatan from master_log where id_mesin='11'") == "konfirmasi terpilih", "");
            Cek("K7", "tidak ada jejak untuk ID yang ditolak", Teks(c, "select count(*) from master_log where id_mesin in ('13','14','15','16','17')") == "0", "");

            lewat.Clear();
            g = MasterUbah.KonfirmasiBanyak(c, new List<string> { "11", "12" }, "uji@pc", "manager", lewat, out ok);
            Cek("K8", "konfirmasi ulang: 0 berhasil, 2 dilewati", g == "" && ok == 0 && lewat.Count == 2, "berhasil " + ok + ", dilewati " + lewat.Count);

            List<string> banyak = new List<string> { "20" };
            for (int i = 0; i < 50; i++) { banyak.Add("9" + (1000 + i)); }
            lewat.Clear();
            g = MasterUbah.KonfirmasiBanyak(c, banyak, "uji@pc", "manager", lewat, out ok);
            Cek("K9", "51 ID: seluruhnya ditolak, ID 20 tetap draf", g.Length > 0 && ok == 0 && Teks(c, "select status from user_master where id_mesin='20'") == "draf", g);

            g = MasterUbah.KonfirmasiBanyak(c, new List<string>(), "uji@pc", "manager", lewat, out ok);
            Cek("K10", "daftar kosong ditolak", g.Length > 0 && ok == 0, g);

            g = MasterUbah.KonfirmasiBanyak(c, new List<string> { "20" }, "uji@pc", "manager", lewat, out ok);
            Cek("K11", "tepat satu ID sah berhasil", g == "" && ok == 1 && Teks(c, "select status from user_master where id_mesin='20'") == "dikonfirmasi", "");

            string satu = MasterUbah.Konfirmasi(c, "tidak-ada", "uji@pc", "manager");
            Cek("K12", "ID tidak ada ditolak dengan pesan", satu.Length > 0, satu);
        }
    }
}