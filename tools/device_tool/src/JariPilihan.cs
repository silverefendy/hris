using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Memilih jari yang dikirim dan membaca sisa kapasitas mesin. Tidak menulis apa pun.
    public static class JariPilihan
    {
        static readonly int[] Urutan = { 6, 3, 5, 4, 7, 2, 8, 1, 9, 0 };
        static readonly string[] Nama = {
            "Kelingking kiri", "Jari manis kiri", "Jari tengah kiri", "Telunjuk kiri", "Jempol kiri",
            "Jempol kanan", "Telunjuk kanan", "Jari tengah kanan", "Jari manis kanan", "Kelingking kanan" };

        // maks = 0 berarti semua jari
        public static Dictionary<string, List<JariKirim>> Batasi(Dictionary<string, List<JariKirim>> semua, int maks)
        {
            Dictionary<string, List<JariKirim>> hasil = new Dictionary<string, List<JariKirim>>();
            foreach (KeyValuePair<string, List<JariKirim>> kv in semua)
            {
                List<JariKirim> l = new List<JariKirim>(kv.Value);
                l.Sort(delegate (JariKirim a, JariKirim b) { return Array.IndexOf(Urutan, a.Jari).CompareTo(Array.IndexOf(Urutan, b.Jari)); });
                if (maks > 0 && l.Count > maks) { l.RemoveRange(maks, l.Count - maks); }
                hasil[kv.Key] = l;
            }
            return hasil;
        }

        public static string Sebut(List<JariKirim> l)
        {
            List<string> s = new List<string>();
            foreach (JariKirim j in l) { s.Add(j.Jari >= 0 && j.Jari < 10 ? Nama[j.Jari] : "Jari " + j.Jari); }
            return string.Join(", ", s.ToArray());
        }

        // -1 = tidak terbaca
        public static int SisaJari(string namaMesin)
        {
            if (HubunganMesin.Buka == null) { return -1; }
            object zk = null;
            try
            {
                zk = HubunganMesin.Buka(namaMesin);
                if (zk == null) { return -1; }
                foreach (string[] r in Dev.InfoRows(zk))
                {
                    int n;
                    if (r.Length > 2 && r[1] == "Sisa jari" && int.TryParse(r[2], out n)) { return n; }
                }
                return -1;
            }
            catch (Exception) { return -1; }
            finally { if (zk != null && HubunganMesin.Tutup != null) { HubunganMesin.Tutup(zk); } }
        }
    }
}