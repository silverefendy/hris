using System;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

// Menerapkan master user ke user_master pada database asli.
// Argumen: <berkas db> [tulis]. Tanpa "tulis" hanya pratinjau (koneksi Read Only).
public static class TulisMasterTool
{
    public static int Main(string[] args)
    {
        string berkas = args.Length > 0 ? args[0] : "";
        bool tulis = args.Length > 1 && args[1] == "tulis";
        if (berkas.Length == 0 || !File.Exists(berkas))
        {
            Console.WriteLine("Berkas database tidak ditemukan: " + berkas);
            return 1;
        }
        string cs = "Data Source=" + berkas + ";Version=3;Default Timeout=10;" + (tulis ? "" : "Read Only=True;");
        using (SQLiteConnection c = new SQLiteConnection(cs))
        {
            c.Open();
            long versi;
            using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA user_version", c)) { versi = Convert.ToInt64(cmd.ExecuteScalar()); }
            Console.WriteLine("Database: " + berkas + " (skema v" + versi + ")");
            Console.WriteLine("Mode    : " + (tulis ? "TULIS" : "PRATINJAU (tidak menulis)"));
            if (versi < 8)
            {
                Console.WriteLine("Butuh skema v8 atau lebih baru.");
                return 1;
            }
            MasterLaporan lap = MasterUser.Hitung(c);
            HasilTulisMaster h = MasterTulis.Terapkan(c, lap, tulis);

            Console.WriteLine();
            Console.WriteLine("Calon master                : " + h.Calon + " (draf " + h.Draf + ", konflik " + h.Konflik + ")");
            Console.WriteLine("Ditambah                    : " + h.Ditambah);
            Console.WriteLine("Diperbarui                  : " + h.Diperbarui);
            Console.WriteLine("Tanpa perubahan             : " + h.TanpaPerubahan);
            Console.WriteLine("Dilewati (manual/nonaktif)  : " + h.Dilewati);
            Console.WriteLine();
            Console.WriteLine("Isi user_master sekarang" + (tulis ? "" : " (belum berubah)") + ":");
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT status, COUNT(*) FROM user_master GROUP BY status ORDER BY status", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                bool ada = false;
                while (r.Read()) { ada = true; Console.WriteLine("  " + Convert.ToString(r.GetValue(0)) + " : " + Convert.ToString(r.GetValue(1))); }
                if (!ada) { Console.WriteLine("  (kosong)"); }
            }
        }
        return 0;
    }
}