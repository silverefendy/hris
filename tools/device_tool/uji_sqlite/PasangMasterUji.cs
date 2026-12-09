using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;

namespace PasangMasterUji
{
    // Menambah ID uji (99901, 99902) ke user_master lokal. Tidak menyentuh HRIS, mesin, atau template_master.
    static class Program
    {
        class Kol
        {
            public string Nama = "";
            public string Tipe = "";
            public bool NotNull;
            public bool AdaDefault;
            public bool Pk;
        }

        static string Skalar(SQLiteConnection c, string sql)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
            {
                object o = cmd.ExecuteScalar();
                return o == null ? "" : Convert.ToString(o);
            }
        }

        static List<Kol> Kolom(SQLiteConnection c, string tabel)
        {
            List<Kol> l = new List<Kol>();
            using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA table_info(" + tabel + ")", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    Kol k = new Kol();
                    k.Nama = Convert.ToString(r.GetValue(1));
                    k.Tipe = Convert.ToString(r.GetValue(2));
                    k.NotNull = Convert.ToInt32(r.GetValue(3)) == 1;
                    k.AdaDefault = !r.IsDBNull(4);
                    k.Pk = Convert.ToInt32(r.GetValue(5)) > 0;
                    l.Add(k);
                }
            }
            return l;
        }

        static void TampilBaris(SQLiteConnection c)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, nama_mesin, sumber, status FROM user_master WHERE id_mesin IN ('99901','99902') ORDER BY id_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                int n = 0;
                while (r.Read())
                {
                    n++;
                    Console.WriteLine("  " + Convert.ToString(r.GetValue(0)) + " | " + Convert.ToString(r.GetValue(1)) + " | sumber=" + Convert.ToString(r.GetValue(2)) + " | status=" + Convert.ToString(r.GetValue(3)));
                }
                if (n == 0) { Console.WriteLine("  (tidak ada baris 99901/99902 di user_master)"); }
            }
        }

        static int Main(string[] args)
        {
            if (args.Length < 2) { Console.WriteLine("Pemakaian: PasangMasterUji.exe <berkas.sqlite> <dry|terapkan|bersihkan>"); return 2; }
            string berkas = args[0];
            string mode = args[1];
            if (!File.Exists(berkas)) { Console.WriteLine("Berkas tidak ada: " + berkas); return 2; }
            bool tulis = (mode == "terapkan" || mode == "bersihkan");

            string[] ids = new string[] { "99901", "99902" };
            string[] namaUji = new string[] { "UJI JARI", "Uji no 2" };

            using (SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Read Only=" + (tulis ? "False" : "True")))
            {
                c.Open();
                Console.WriteLine("Versi skema (user_version): " + Skalar(c, "PRAGMA user_version"));

                List<Kol> kol = Kolom(c, "user_master");
                if (kol.Count == 0) { Console.WriteLine("Tabel user_master tidak ada."); return 2; }
                Console.WriteLine("Kolom user_master:");
                HashSet<string> ada = new HashSet<string>();
                foreach (Kol k in kol)
                {
                    ada.Add(k.Nama);
                    Console.WriteLine("  " + k.Nama + " " + k.Tipe + (k.NotNull ? " NOT NULL" : "") + (k.AdaDefault ? " (ada nilai bawaan)" : "") + (k.Pk ? " PK" : ""));
                }

                List<string> masalah = new List<string>();
                if (!ada.Contains("id_mesin")) { masalah.Add("kolom id_mesin tidak ada"); }
                if (!ada.Contains("nama_mesin")) { masalah.Add("kolom nama_mesin tidak ada"); }
                HashSet<string> kita = new HashSet<string>();
                kita.Add("id_mesin"); kita.Add("nama_mesin"); kita.Add("privilege");
                kita.Add("sumber"); kita.Add("dibuat"); kita.Add("diubah");
                foreach (Kol k in kol)
                {
                    if (k.NotNull && !k.AdaDefault && !k.Pk && !kita.Contains(k.Nama)) { masalah.Add("kolom wajib tanpa nilai bawaan: " + k.Nama); }
                }

                Console.WriteLine();
                Console.WriteLine("Keadaan sekarang:");
                for (int i = 0; i < ids.Length; i++)
                {
                    string di = Skalar(c, "SELECT COUNT(*) FROM user_master WHERE id_mesin = '" + ids[i] + "'");
                    string dt = "(tabel tidak ada)";
                    try { dt = Skalar(c, "SELECT COUNT(*) FROM template_master WHERE id_mesin = '" + ids[i] + "'"); } catch (Exception) { }
                    Console.WriteLine("  " + ids[i] + ": user_master=" + di + " baris, template_master=" + dt + " baris");
                }
                TampilBaris(c);

                if (masalah.Count > 0)
                {
                    Console.WriteLine();
                    foreach (string m in masalah) { Console.WriteLine("MASALAH: " + m); }
                    if (tulis) { Console.WriteLine("Tidak ada yang ditulis."); return 1; }
                }

                if (!tulis)
                {
                    Console.WriteLine();
                    Console.WriteLine("Mode DRY-RUN: tidak ada yang diubah.");
                    return masalah.Count == 0 ? 0 : 1;
                }

                string sekarang = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                using (SQLiteTransaction t = c.BeginTransaction())
                {
                    for (int i = 0; i < ids.Length; i++)
                    {
                        if (mode == "bersihkan")
                        {
                            using (SQLiteCommand del = new SQLiteCommand("DELETE FROM user_master WHERE id_mesin = @id AND sumber = 'uji'", c, t))
                            {
                                del.Parameters.AddWithValue("@id", ids[i]);
                                int n = del.ExecuteNonQuery();
                                Console.WriteLine("Dihapus " + ids[i] + ": " + n + " baris");
                            }
                            continue;
                        }

                        string ada1 = Skalar(c, "SELECT COUNT(*) FROM user_master WHERE id_mesin = '" + ids[i] + "'");
                        if (ada1 != "0") { Console.WriteLine("Dilewati " + ids[i] + ": sudah ada."); continue; }

                        List<string> cols = new List<string>();
                        List<object> vals = new List<object>();
                        cols.Add("id_mesin"); vals.Add(ids[i]);
                        cols.Add("nama_mesin"); vals.Add(namaUji[i]);
                        if (ada.Contains("privilege")) { cols.Add("privilege"); vals.Add(0); }
                        if (ada.Contains("sumber")) { cols.Add("sumber"); vals.Add("uji"); }
                        if (ada.Contains("dibuat")) { cols.Add("dibuat"); vals.Add(sekarang); }
                        if (ada.Contains("diubah")) { cols.Add("diubah"); vals.Add(sekarang); }

                        string sql = "INSERT INTO user_master (" + string.Join(", ", cols.ToArray()) + ") VALUES (@p0";
                        for (int j = 1; j < cols.Count; j++) { sql += ", @p" + j; }
                        sql += ")";
                        using (SQLiteCommand ins = new SQLiteCommand(sql, c, t))
                        {
                            for (int j = 0; j < vals.Count; j++) { ins.Parameters.AddWithValue("@p" + j, vals[j]); }
                            ins.ExecuteNonQuery();
                        }
                        Console.WriteLine("Ditambah " + ids[i] + " (" + namaUji[i] + ")");
                    }
                    t.Commit();
                }

                Console.WriteLine();
                Console.WriteLine("Keadaan setelah:");
                TampilBaris(c);
                return 0;
            }
        }
    }
}