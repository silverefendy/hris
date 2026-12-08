using System;
using System.Collections.Generic;

namespace HrisDeviceTool.Data
{
    // K1 tahap 1: logika memilih user yang akan dikirim ke satu mesin.
    // Murni logika. Tidak membaca atau menulis mesin, database, atau berkas.

    public class CalonKirim
    {
        public string Id = "";
        public string Nama = "";
    }

    public class BarisKirim
    {
        public string Id = "";
        public string Nama = "";
        public int JariAman;
        public int JariKonflik;
        public string Tanda = "";
    }

    public class DilewatiKirim
    {
        public string Id = "";
        public string Nama = "";
        public string Alasan = "";
    }

    public class HasilPilihKirim
    {
        public List<BarisKirim> Terpilih = new List<BarisKirim>();
        public List<BarisKirim> Tersisa = new List<BarisKirim>();
        public List<DilewatiKirim> Dilewati = new List<DilewatiKirim>();
        public bool MelebihiBatas;
        public int Batas;
    }

    public static class KirimMesinPilih
    {
        public const int BatasBawaan = 20;

        public const string TandaSiap = "jari siap";
        public const string TandaTanpaJari = "tanpa jari";
        public const string TandaKonflik = "jari konflik dilewati";
        public const string TandaJariOff = "jari tidak disertakan";

        public const string AlasanSudahAda = "sudah ada di mesin";
        public const string AlasanIdKosong = "ID kosong";
        public const string AlasanNamaKosong = "nama kosong";
        public const string AlasanDobel = "ID dobel di daftar";

        static int Banding(string a, string b)
        {
            long x, y;
            bool px = long.TryParse(a, out x);
            bool py = long.TryParse(b, out y);
            if (px && py)
            {
                int c = x.CompareTo(y);
                if (c != 0) { return c; }
                return string.CompareOrdinal(a, b);
            }
            if (px) { return -1; }
            if (py) { return 1; }
            return string.CompareOrdinal(a, b);
        }

        static int Ambil(Dictionary<string, int> kamus, string id)
        {
            int n;
            if (kamus != null && kamus.TryGetValue(id, out n)) { return n; }
            return 0;
        }

        public static HasilPilihKirim Susun(List<CalonKirim> calon, HashSet<string> idDiMesin,
            Dictionary<string, int> jariAman, Dictionary<string, int> jariKonflik,
            bool sertakanJari, HashSet<string> dicentang, int batas)
        {
            if (batas < 1) { throw new ArgumentOutOfRangeException("batas", "Batas minimal 1."); }

            HasilPilihKirim h = new HasilPilihKirim();
            h.Batas = batas;
            List<BarisKirim> layak = new List<BarisKirim>();
            HashSet<string> terlihat = new HashSet<string>();

            if (calon != null)
            {
                foreach (CalonKirim c in calon)
                {
                    string id = (c.Id ?? "").Trim();
                    string nama = (c.Nama ?? "").Trim();
                    DilewatiKirim d = new DilewatiKirim();
                    d.Id = id;
                    d.Nama = nama;

                    if (id.Length == 0) { d.Alasan = AlasanIdKosong; h.Dilewati.Add(d); continue; }
                    if (!terlihat.Add(id)) { d.Alasan = AlasanDobel; h.Dilewati.Add(d); continue; }
                    if (idDiMesin != null && idDiMesin.Contains(id)) { d.Alasan = AlasanSudahAda; h.Dilewati.Add(d); continue; }
                    if (nama.Length == 0) { d.Alasan = AlasanNamaKosong; h.Dilewati.Add(d); continue; }

                    BarisKirim b = new BarisKirim();
                    b.Id = id;
                    b.Nama = nama;
                    b.JariAman = Ambil(jariAman, id);
                    b.JariKonflik = Ambil(jariKonflik, id);
                    if (!sertakanJari) { b.Tanda = TandaJariOff; }
                    else if (b.JariKonflik > 0) { b.Tanda = TandaKonflik; }
                    else if (b.JariAman == 0) { b.Tanda = TandaTanpaJari; }
                    else { b.Tanda = TandaSiap; }
                    layak.Add(b);
                }
            }

            layak.Sort(delegate (BarisKirim p, BarisKirim q) { return Banding(p.Id, q.Id); });

            if (dicentang != null)
            {
                List<BarisKirim> pilih = new List<BarisKirim>();
                foreach (BarisKirim b in layak) { if (dicentang.Contains(b.Id)) { pilih.Add(b); } }
                if (pilih.Count > batas) { h.MelebihiBatas = true; return h; }
                h.Terpilih = pilih;
                return h;
            }

            for (int i = 0; i < layak.Count; i++)
            {
                if (i < batas) { h.Terpilih.Add(layak[i]); } else { h.Tersisa.Add(layak[i]); }
            }
            return h;
        }

        // Konfirmasi kedua: pengguna mengetik nama mesin tujuan.
        public static bool CocokKonfirmasi(string diketik, string namaMesin)
        {
            string a = (diketik ?? "").Trim();
            string b = (namaMesin ?? "").Trim();
            if (a.Length == 0 || b.Length == 0) { return false; }
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }
    }
}