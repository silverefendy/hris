using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Threading;
using HrisDeviceTool;
using HrisDeviceTool.Data;

// Menyusun template_master dari template_jari. Bawaan: pratinjau. Tulis: argumen kedua "tulis".
// Tidak menyentuh mesin. Kata sandi akun (manager ke atas) dibutuhkan untuk membuka kunci template.
public static class TulisTemplateMaster
{
    static string BacaSandi()
    {
        Console.Write("Kata sandi akun yang punya akses template (manager/direksi/administrator): ");
        StringBuilder sb = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) { break; }
            if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) { sb.Length = sb.Length - 1; } continue; }
            if (k.KeyChar != '\0') { sb.Append(k.KeyChar); }
        }
        Console.WriteLine();
        return sb.ToString();
    }

    static byte[] BukaKunci(SQLiteConnection c)
    {
        Dictionary<string, byte[]> d = TemplateStore.BacaKunci(c);
        if (d.Count == 0) { return null; }
        for (int coba = 0; coba < 3; coba++)
        {
            string sandi = BacaSandi();
            foreach (KeyValuePair<string, byte[]> kv in d)
            {
                string teks;
                if (!Crypto.TryDecrypt(kv.Value, sandi, out teks)) { continue; }
                try
                {
                    byte[] kunci = Convert.FromBase64String(teks);
                    if (kunci.Length == 64) { return kunci; }
                }
                catch (FormatException) { }
            }
            Console.WriteLine("Kata sandi itu tidak membuka kunci template.");
            Thread.Sleep(800);
        }
        return null;
    }

    static bool AdaTabel(SQLiteConnection c, string nama)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("SELECT count(*) FROM sqlite_master WHERE type='table' AND name=@n", c))
        {
            cmd.Parameters.AddWithValue("@n", nama);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    public static int Main(string[] args)
    {
        if (args.Length < 1) { Console.WriteLine("Pemakaian: TulisTemplateMaster.exe <berkas hdt.sqlite> [tulis]"); return 2; }
        string db = args[0];
        bool tulis = args.Length > 1 && args[1] == "tulis";
        if (!File.Exists(db)) { Console.WriteLine("Database tidak ditemukan: " + db); return 2; }

        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + db + ";Version=3;Default Timeout=10;"))
        {
            c.Open();
            foreach (string tabel in new string[] { "user_master", "template_jari", "template_master", "master_log", "kunci_template" })
            {
                if (!AdaTabel(c, tabel))
                {
                    Console.WriteLine("Tabel \"" + tabel + "\" tidak ada. Buka HrisDeviceTool.exe versi terbaru sekali (naik skema), lalu ulangi.");
                    return 2;
                }
            }
            Console.WriteLine(tulis ? "MODE TULIS" : "MODE PRATINJAU (tidak ada yang ditulis)");
            byte[] kunci = BukaKunci(c);
            if (kunci == null)
            {
                Console.WriteLine("Kunci template tidak dibuka (belum ada kunci, atau kata sandi salah). Berhenti.");
                return 1;
            }

            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Console.WriteLine();
            Console.WriteLine("Baris template_jari (semua mesin)         : " + lap.BarisTemplate);
            Console.WriteLine("ID master yang layak (draf/manual/dikonfirmasi): " + lap.IdLayak);
            Console.WriteLine("Dilewati, ID tidak ada di master          : " + lap.DilewatiTanpaMaster + "  (ID uji, bukan angka, dsb.)");
            Console.WriteLine("Dilewati, master konflik atau nonaktif    : " + lap.DilewatiStatus);
            Console.WriteLine("Tidak bisa dibuka (kunci salah/data rusak): " + lap.TidakBisaDibuka);
            Console.WriteLine("Jari unik siap masuk master               : " + lap.Baris.Count);
            Console.WriteLine("Jari beda antar mesin (dipilih manual)    : " + lap.DaftarBeda.Count);

            if (lap.TidakBisaDibuka > 0 && lap.Baris.Count == 0)
            {
                Console.WriteLine();
                Console.WriteLine("Tidak ada satu pun yang bisa dibuka. Kemungkinan besar kata sandi/kunci tidak cocok dengan database ini. Berhenti.");
                return 1;
            }

            if (lap.DaftarBeda.Count > 0)
            {
                string csv = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(db)), "template_beda_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
                StringBuilder sb = new StringBuilder("id,jari,mesin,hash8\r\n");
                int tampil = 0;
                foreach (JariBeda b in lap.DaftarBeda)
                {
                    for (int i = 0; i < b.Mesin.Count; i++)
                    {
                        sb.Append(b.Id).Append(',').Append(b.Jari).Append(',').Append(b.Mesin[i]).Append(',').Append(b.Hash[i]).Append("\r\n");
                    }
                    if (tampil < 10)
                    {
                        Console.WriteLine("  beda: ID " + b.Id + " jari " + b.Jari + " di " + string.Join(", ", b.Mesin.ToArray()));
                        tampil++;
                    }
                }
                File.WriteAllText(csv, sb.ToString(), new UTF8Encoding(false));
                if (lap.DaftarBeda.Count > 10) { Console.WriteLine("  ... dan " + (lap.DaftarBeda.Count - 10) + " lagi."); }
                Console.WriteLine("Daftar lengkap (tanpa isi template): " + csv);
            }

            HasilTemplateMaster h = TemplateMaster.Terapkan(c, lap, kunci, tulis);
            Console.WriteLine();
            Console.WriteLine(tulis ? "HASIL TULIS" : "HASIL PRATINJAU");
            Console.WriteLine("Jari ditambah ke master   : " + h.Ditambah);
            Console.WriteLine("Sudah ada dan sama        : " + h.TanpaPerubahan);
            Console.WriteLine("Sudah ada tapi beda (tidak ditimpa): " + h.Dilewati);
            if (tulis) { Console.WriteLine("ID yang tercatat di master_log: " + h.IdBerubah + ". Semua baris dibaca balik dan cocok."); }
            return 0;
        }
    }
}