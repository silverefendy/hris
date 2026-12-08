using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace HrisDeviceTool.Data
{
    // K1 tahap 3a: membuka jari dari template_master. Hanya membaca. Tidak menulis ke mesin atau database.
    // Isi jari hanya ada di memori dan tidak pernah dicatat ke log.

    public class HasilBacaJari
    {
        public Dictionary<string, List<JariKirim>> PerId = new Dictionary<string, List<JariKirim>>();
        public List<string> IdTanpaJari = new List<string>();
        public int JariDibaca;
        public int JariGagalBuka;
        public int JariHashBeda;
    }

    public static class KirimJariMaster
    {
        public static HasilBacaJari Baca(SQLiteConnection c, byte[] kunci, IEnumerable<string> ids)
        {
            if (c == null) { throw new ArgumentNullException("c"); }
            if (kunci == null || kunci.Length < 64) { throw new InvalidOperationException("Kunci master tidak tersedia."); }

            HasilBacaJari h = new HasilBacaJari();
            if (ids == null) { return h; }
            HashSet<string> terlihat = new HashSet<string>();

            foreach (string idMentah in ids)
            {
                string id = (idMentah ?? "").Trim();
                if (id.Length == 0 || !terlihat.Add(id)) { continue; }

                List<JariKirim> daftar = new List<JariKirim>();
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT jari, flag, hash, data FROM template_master WHERE id_mesin = @id ORDER BY jari", c))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SQLiteDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int jari = Convert.ToInt32(r.GetValue(0));
                            int flag = r.IsDBNull(1) ? 0 : Convert.ToInt32(r.GetValue(1));
                            string hash = r.IsDBNull(2) ? "" : Convert.ToString(r.GetValue(2));
                            byte[] blob = r.IsDBNull(3) ? null : (byte[])r.GetValue(3);

                            string isi = "";
                            bool terbuka = false;
                            if (blob != null)
                            {
                                try { terbuka = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(TemplateMaster.KonteksMaster, id, jari), out isi); }
                                catch { terbuka = false; }
                            }
                            if (!terbuka || string.IsNullOrEmpty(isi)) { h.JariGagalBuka++; continue; }

                            // Hash hanya peringatan: keaslian data sudah dijamin oleh segel (HMAC).
                            if (!string.IsNullOrEmpty(hash) && TemplateMaster.Sha(isi) != hash) { h.JariHashBeda++; }

                            JariKirim j = new JariKirim();
                            j.Id = id;
                            j.Jari = jari;
                            j.Flag = flag;
                            j.Isi = isi;
                            daftar.Add(j);
                            h.JariDibaca++;
                        }
                    }
                }

                if (daftar.Count > 0) { h.PerId[id] = daftar; }
                else { h.IdTanpaJari.Add(id); }
            }
            return h;
        }
    }
}