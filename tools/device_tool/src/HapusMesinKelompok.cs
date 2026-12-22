using System;
using System.Collections.Generic;

namespace HrisDeviceTool.Data
{
    // Memilih ID yang dicentang otomatis di layar hapus. Murni logika, tidak menghapus apa pun.
    public class DataKelompok
    {
        public Dictionary<string, string> DeptId = new Dictionary<string, string>();
        public Dictionary<string, string> Induk = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Pembagian = new HashSet<string>();
        public HashSet<string> DaftarHapus = new HashSet<string>();
    }

    public static class HapusMesinKelompok
    {
        public const int Manual = 0;
        public const int Department = 1;
        public const int MasukPembagian = 2;
        public const int LuarPembagian = 3;
        public const int DariDaftarHapus = 4;

        // Department user beserta semua induknya. Aman terhadap siklus.
        static List<string> Rantai(string dept, DataKelompok d)
        {
            List<string> l = new List<string>();
            HashSet<string> lihat = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string x = (dept ?? "").Trim();
            while (x.Length > 0 && lihat.Add(x))
            {
                l.Add(x);
                string induk;
                x = d.Induk.TryGetValue(x, out induk) ? (induk ?? "").Trim() : "";
            }
            return l;
        }

        public static SortedDictionary<string, int> DaftarDepartment(IEnumerable<string> idDiMesin, DataKelompok d)
        {
            SortedDictionary<string, int> h = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in idDiMesin)
            {
                string dept;
                if (!d.DeptId.TryGetValue(id, out dept)) { continue; }
                foreach (string x in Rantai(dept, d))
                {
                    int n;
                    h.TryGetValue(x, out n);
                    h[x] = n + 1;
                }
            }
            return h;
        }

        public static HashSet<string> Pilih(int mode, string deptPilihan, IEnumerable<string> idDiMesin, DataKelompok d)
        {
            HashSet<string> h = new HashSet<string>();
            if (d == null || idDiMesin == null) { return h; }
            // Pembagian kosong: jangan memilih apa pun, supaya "di luar pembagian" tidak berarti semua orang.
            if ((mode == MasukPembagian || mode == LuarPembagian) && d.Pembagian.Count == 0) { return h; }
            string mau = (deptPilihan ?? "").Trim();
            foreach (string id in idDiMesin)
            {
                if (mode == Department)
                {
                    string dept;
                    if (mau.Length == 0 || !d.DeptId.TryGetValue(id, out dept)) { continue; }
                    foreach (string x in Rantai(dept, d))
                    {
                        if (string.Equals(x, mau, StringComparison.OrdinalIgnoreCase)) { h.Add(id); break; }
                    }
                }
                else if (mode == MasukPembagian) { if (d.Pembagian.Contains(id)) { h.Add(id); } }
                else if (mode == LuarPembagian) { if (!d.Pembagian.Contains(id)) { h.Add(id); } }
                else if (mode == DariDaftarHapus) { if (d.DaftarHapus.Contains(id)) { h.Add(id); } }
            }
            return h;
        }
    }
}