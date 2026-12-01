using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;

// Diagnosa: karyawan aktif atau ID lama? Membandingkan user_mesin, karyawan_hris, dan log_absensi.
// Hanya membaca. Hanya mencetak ID dan angka, tanpa nama.
public static class DiagAktif
{
    static string Rapi(string s)
    {
        if (s == null) { return ""; }
        return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    static bool Angka(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 18) { return false; }
        foreach (char ch in s) { if (ch < '0' || ch > '9') { return false; } }
        return true;
    }

    static string Pilih(List<string> kolom, string[] calon)
    {
        foreach (string x in calon)
        {
            foreach (string k in kolom) { if (string.Equals(k, x, StringComparison.OrdinalIgnoreCase)) { return k; } }
        }
        return null;
    }

    static string Gabung(List<string> l, int maks)
    {
        List<string> h = new List<string>();
        for (int i = 0; i < l.Count && i < maks; i++) { h.Add(l[i]); }
        return string.Join(", ", h.ToArray()) + (l.Count > maks ? " ... (+" + (l.Count - maks) + ")" : "");
    }

    public static int Main(string[] args)
    {
        string berkas = args.Length > 0 ? args[0] : "";
        if (berkas.Length == 0 || !File.Exists(berkas)) { Console.WriteLine("Database tidak ditemukan."); return 1; }
        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;Read Only=True;Default Timeout=10;"))
        {
            c.Open();
            List<string> kolom = new List<string>();
            using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA table_info(log_absensi)", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { kolom.Add(Convert.ToString(r.GetValue(1))); }
            }
            string idCol = Pilih(kolom, new string[] { "id_mesin", "id_finger", "pin", "user_id", "id_user", "id" });
            string tglCol = Pilih(kolom, new string[] { "waktu", "waktu_log", "tanggal", "timestamp", "punch_time", "tgl", "jam" });
            Console.WriteLine("Kolom log_absensi: " + string.Join(", ", kolom.ToArray()));
            if (idCol == null || tglCol == null)
            {
                Console.WriteLine("Kolom ID atau waktu tidak dikenali. Kirim baris 'Kolom log_absensi' di atas ke Claude.");
                return 0;
            }
            Console.WriteLine("Dipakai: ID = " + idCol + ", waktu = " + tglCol);

            string maxStr;
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT MAX(" + tglCol + ") FROM log_absensi", c))
            { object o = cmd.ExecuteScalar(); maxStr = o == null || o == DBNull.Value ? "" : Convert.ToString(o); }
            DateTime maxDt;
            if (!DateTime.TryParse(maxStr, out maxDt))
            {
                Console.WriteLine("Format waktu tidak terbaca (nilai terbesar: '" + maxStr + "'). Kirim ke Claude.");
                return 0;
            }
            string batas = maxDt.AddDays(-60).ToString("yyyy-MM-dd");
            Console.WriteLine("Log terbaru: " + maxStr + " | jendela 60 hari mulai " + batas);

            HashSet<string> aktif = new HashSet<string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT DISTINCT " + idCol + " FROM log_absensi WHERE " + tglCol + " >= @b", c))
            {
                cmd.Parameters.AddWithValue("@b", batas);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) { if (!r.IsDBNull(0)) { aktif.Add(Rapi(Convert.ToString(r.GetValue(0)))); } }
                }
            }
            Console.WriteLine("ID unik punya log di jendela: " + aktif.Count);

            HashSet<string> mesin = new HashSet<string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT DISTINCT id_mesin FROM user_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { if (!r.IsDBNull(0)) { mesin.Add(Rapi(Convert.ToString(r.GetValue(0)))); } }
            }
            HashSet<string> hris = new HashSet<string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_finger FROM karyawan_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { if (!r.IsDBNull(0)) { string x = Rapi(Convert.ToString(r.GetValue(0))); if (x.Length > 0) { hris.Add(x); } } }
            }

            Console.WriteLine();
            Console.WriteLine("== 1. Calon master tanpa HRIS (ID angka < 99000)");
            int total = 0, adaLog = 0, lamaTot = 0, lamaLog = 0, baruTot = 0, baruLog = 0;
            List<string> perluDaftar = new List<string>();
            foreach (string id in mesin)
            {
                if (!Angka(id) || long.Parse(id) >= 99000) { continue; }
                if (hris.Contains(id)) { continue; }
                total++;
                bool baru = long.Parse(id) >= 10000;
                bool log = aktif.Contains(id);
                if (baru) { baruTot++; if (log) { baruLog++; } } else { lamaTot++; if (log) { lamaLog++; } }
                if (log) { adaLog++; perluDaftar.Add(id); }
            }
            perluDaftar.Sort(delegate(string a, string b) { return long.Parse(a).CompareTo(long.Parse(b)); });
            Console.WriteLine("total " + total + " | punya log 60 hari " + adaLog);
            Console.WriteLine("ID < 10000 (lama): " + lamaTot + ", punya log " + lamaLog);
            Console.WriteLine("ID >= 10000      : " + baruTot + ", punya log " + baruLog);
            Console.WriteLine("ID aktif tapi belum di HRIS (maks 80): " + Gabung(perluDaftar, 80));

            Console.WriteLine();
            Console.WriteLine("== 2. id_finger HRIS tanpa user di mesin");
            List<string> tanpaMesin = new List<string>();
            List<string> denganLog = new List<string>();
            foreach (string id in hris)
            {
                if (mesin.Contains(id)) { continue; }
                tanpaMesin.Add(id);
                if (aktif.Contains(id)) { denganLog.Add(id); }
            }
            tanpaMesin.Sort(delegate(string a, string b) { if (Angka(a) && Angka(b)) { return long.Parse(a).CompareTo(long.Parse(b)); } return string.CompareOrdinal(a, b); });
            Console.WriteLine("total " + tanpaMesin.Count + " | punya log 60 hari " + denganLog.Count);
            Console.WriteLine("ID tanpa user mesin (maks 100): " + Gabung(tanpaMesin, 100));
            Console.WriteLine("Yang punya log tapi tidak ada di mesin (ID tidak cocok?): " + Gabung(denganLog, 100));
        }
        return 0;
    }
}