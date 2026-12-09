using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace HrisDeviceTool.Data
{
    // Jari konflik: jari (ID + nomor jari) yang isinya berbeda antar mesin di snapshot.
    // Murni baca. Tidak butuh sandi karena hanya membandingkan hash di template_jari.
    public static class KirimJariKonflik
    {
        public static Dictionary<string, int> Hitung(SQLiteConnection c)
        {
            Dictionary<string, int> hasil = new Dictionary<string, int>();
            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT id_mesin, COUNT(*) FROM (SELECT id_mesin, jari FROM template_jari GROUP BY id_mesin, jari HAVING COUNT(DISTINCT hash) > 1) GROUP BY id_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string id = Convert.ToString(r.GetValue(0)).Trim();
                    if (id.Length > 0) { hasil[id] = Convert.ToInt32(r.GetValue(1)); }
                }
            }
            return hasil;
        }
    }
}