using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Arsip (bisa dikembalikan) dan hapus permanen karyawan di database lokal. Mesin tidak disentuh.
    public static class ArsipKaryawan
    {
        static readonly string[] Tabel = { "user_mesin", "template_jari", "user_master", "template_master", "jadwal_karyawan", "arsip_karyawan" };
        const int SimpanCadangan = 3;

        public static void Atur(List<Karyawan> daftar, bool arsip)
        {
            using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
            {
                ArsipDb.Siapkan(c);
                using (SQLiteTransaction t = c.BeginTransaction())
                {
                    string sql = arsip
                        ? "INSERT OR REPLACE INTO arsip_karyawan (id_mesin, waktu, oleh) VALUES (@i, @w, @o)"
                        : "DELETE FROM arsip_karyawan WHERE id_mesin = @i";
                    foreach (Karyawan k in daftar)
                    {
                        using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
                        {
                            cmd.Parameters.AddWithValue("@i", k.Id);
                            cmd.Parameters.AddWithValue("@w", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                            cmd.Parameters.AddWithValue("@o", Peran.NamaAktif);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    t.Commit();
                }
            }
            AuditLog.Kat = "sistem";
            AuditLog.Tulis(arsip ? "Arsipkan karyawan" : "Kembalikan arsip", Ringkas(daftar));
        }

        public static void HapusPermanen(List<Karyawan> daftar)
        {
            string berkas = HdtDatabase.BerkasDefault();
            using (SQLiteConnection c = HdtDatabase.Buka(berkas))
            {
                ArsipDb.Siapkan(c);
                string folder = Path.GetDirectoryName(berkas);
                HdtDatabase.Cadangkan(c, Path.Combine(folder, "hdt_sebelum_hapus_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sqlite"));
                using (SQLiteTransaction t = c.BeginTransaction())
                {
                    foreach (Karyawan k in daftar)
                    {
                        foreach (string nama in Tabel)
                        {
                            using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM " + nama + " WHERE id_mesin = @i", c, t))
                            {
                                cmd.Parameters.AddWithValue("@i", k.Id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    t.Commit();
                }
                BuangCadanganLama(folder);
            }
            AuditLog.Kat = "sistem";
            AuditLog.Tulis("Hapus karyawan", Ringkas(daftar));
        }

        // Hanya cadangan buatan fitur ini yang dibatasi, supaya folder data tidak membengkak.
        static void BuangCadanganLama(string folder)
        {
            string[] ada = Directory.GetFiles(folder, "hdt_sebelum_hapus_*.sqlite");
            Array.Sort(ada, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ada.Length - SimpanCadangan; i++)
            {
                try { File.Delete(ada[i]); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        static string Ringkas(List<Karyawan> daftar)
        {
            List<string> id = new List<string>();
            foreach (Karyawan k in daftar) { id.Add(k.Id); }
            string s = string.Join(", ", id.ToArray());
            return daftar.Count + " ID: " + (s.Length > 150 ? s.Substring(0, 150) + "..." : s);
        }
    }
}
