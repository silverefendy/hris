using System;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

// Mencetak laporan dry-run master user dari database lokal. Hanya membaca.
public static class LaporanMaster
{
    static void Judul(string t)
    {
        Console.WriteLine();
        Console.WriteLine("== " + t);
    }

    public static int Main(string[] args)
    {
        string berkas = args.Length > 0 ? args[0] : "";
        int maks = 40;
        if (args.Length > 1) { int.TryParse(args[1], out maks); }
        bool nama = args.Length > 2 && args[2] == "nama";
        if (berkas.Length == 0 || !File.Exists(berkas))
        {
            Console.WriteLine("Berkas database tidak ditemukan: " + berkas);
            return 1;
        }
        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;Read Only=True;Default Timeout=10;"))
        {
            c.Open();
            long versi;
            using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA user_version", c)) { versi = Convert.ToInt64(cmd.ExecuteScalar()); }
            Console.WriteLine("Database: " + berkas + " (skema v" + versi + ")");
            if (versi < 2)
            {
                Console.WriteLine("Skema terlalu lama (butuh minimal v2).");
                return 1;
            }
            MasterLaporan lap = MasterUser.Hitung(c);

            Judul("Ringkasan");
            Console.WriteLine("Baris user_mesin                     : " + lap.BarisUserMesin);
            Console.WriteLine("ID berbeda                           : " + lap.IdBerbeda);
            Console.WriteLine("ID uji dilewati (>= " + MasterUser.BatasUji + ")        : " + lap.IdUji.Count);
            Console.WriteLine("ID bukan angka (perlu dicek)         : " + lap.BukanAngka.Count);
            Console.WriteLine("Calon baris master                   : " + lap.Baris.Count);
            Console.WriteLine("  siap                               : " + lap.Siap);
            Console.WriteLine("  konflik                            : " + lap.Konflik);
            Console.WriteLine("    karena nama                      : " + lap.KonflikNama);
            Console.WriteLine("    karena privilege                 : " + lap.KonflikPrivilege);
            Console.WriteLine("    karena nomor kartu               : " + lap.KonflikKartu);
            Console.WriteLine("    karena id_finger ganda di HRIS   : " + lap.KonflikHris);
            Console.WriteLine("Nama diisi dari HRIS (siap)          : " + lap.NamaDariHris);
            Console.WriteLine("Nama kosong, diisi nanti (siap)    : " + lap.NamaKosong);
            Console.WriteLine("Nama beda tanda baca (siap)          : " + lap.NamaTandaBaca);
            Console.WriteLine("Nama typo (konflik ringan)           : " + lap.NamaTypo);
            Console.WriteLine("Nama mirip (konflik ringan)          : " + lap.NamaMirip);
            Console.WriteLine("Nama beda total (tinjau HRD)         : " + lap.NamaBeda);
            Console.WriteLine("Calon master belum ada di HRIS       : " + lap.TanpaHris);
            Console.WriteLine("id_finger di HRIS tanpa user di mesin: " + lap.HrisTanpaMesin);

            Judul("Konflik (maks " + maks + ")");
            int n = 0;
            foreach (MasterBaris b in lap.Baris)
            {
                if (b.Status != "konflik") { continue; }
                n++;
                if (n > maks) { Console.WriteLine("... masih ada lagi"); break; }
                string baris = b.IdMesin + " | " + b.JumlahMesin + " mesin | " + string.Join("; ", b.Catatan.ToArray());
                if (nama && b.Varian.Count > 0) { baris += " | " + string.Join(" / ", b.Varian.ToArray()); }
                Console.WriteLine(baris);
            }

            Judul("ID bukan angka (maks " + maks + ")");
            for (int i = 0; i < lap.BukanAngka.Count && i < maks; i++) { Console.WriteLine(lap.BukanAngka[i]); }

            Judul("ID uji dilewati (maks " + maks + ")");
            for (int i = 0; i < lap.IdUji.Count && i < maks; i++) { Console.WriteLine(lap.IdUji[i]); }
        }
        return 0;
    }
}