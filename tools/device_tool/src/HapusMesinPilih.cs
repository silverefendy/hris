using System;
using System.Collections.Generic;

namespace HrisDeviceTool.Data
{
    // K2 tahap 1: logika memilih user yang akan DIHAPUS dari satu mesin.
    // Murni logika. Tidak membaca atau menulis mesin, database, atau berkas.
    // Pengaman: daftar ID di mesin wajib diberikan (hasil tarik ulang), tahap awal hanya ID uji 999xx,
    // ID tanpa cadangan di master dilewati, dan jumlah per klik dibatasi.

    public class CalonHapus
    {
        public bool Admin;
        public string Id = "";
        public string Nama = "";
        public bool AdaCadangan;
    }

    public class BarisHapus
    {
        public string Id = "";
        public string Nama = "";
        public bool AdaCadangan;
        public string Tanda = "";
    }

    public class DilewatiHapus
    {
        public string Id = "";
        public string Nama = "";
        public string Alasan = "";
    }

    public class HasilPilihHapus
    {
        public List<BarisHapus> Terpilih = new List<BarisHapus>();
        public List<BarisHapus> Tersisa = new List<BarisHapus>();
        public List<DilewatiHapus> Dilewati = new List<DilewatiHapus>();
        public bool MelebihiBatas;
        public int Batas;
    }

    public static class HapusMesinPilih
    {
        public const int BatasBawaan = 5;
        public const int BatasMaks = 100;

        // Kunci ID uji 999xx sudah dibuka (22 Des 2026). Ubah ke true untuk mengunci lagi.
        public static readonly bool TahapAwalHanyaIdUji = false;

        public const string TandaSiap = "siap dihapus";
        public const string TandaTanpaCadangan = "tanpa cadangan (dipaksa)";

        public const string AlasanIdKosong = "ID kosong";
        public const string AlasanDobel = "ID dobel di daftar";
        public const string AlasanTidakAda = "tidak ada di mesin";
        public const string AlasanBukanIdUji = "bukan ID uji 999xx (tahap awal)";
        public const string AlasanTanpaCadangan = "belum ada cadangan di master";
        public const string AlasanAdmin = "admin mesin (dilindungi)";

        // ID uji: tepat 5 angka 0-9 berawalan 999. Angka bentuk lain (mis. lebar penuh) tidak dihitung.
        public static bool IdUji(string id)
        {
            string s = (id ?? "").Trim();
            if (s.Length != 5 || !s.StartsWith("999", StringComparison.Ordinal)) { return false; }
            for (int i = 0; i < s.Length; i++) { if (s[i] < '0' || s[i] > '9') { return false; } }
            return true;
        }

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

        // idDiMesin WAJIB (hasil tarik ulang dari mesin). Tanpa itu, penghapusan tidak boleh dihitung.
        public static HasilPilihHapus Susun(List<CalonHapus> calon, HashSet<string> idDiMesin,
            bool hanyaIdUji, bool izinTanpaCadangan, HashSet<string> dicentang, int batas)
        {
            if (idDiMesin == null) { throw new ArgumentNullException("idDiMesin", "Daftar ID di mesin wajib (tarik ulang dulu)."); }
            if (batas < 1 || batas > BatasMaks) { throw new ArgumentOutOfRangeException("batas", "Batas harus 1 sampai " + BatasMaks + "."); }

            HasilPilihHapus h = new HasilPilihHapus();
            h.Batas = batas;
            List<BarisHapus> layak = new List<BarisHapus>();
            HashSet<string> terlihat = new HashSet<string>();

            if (calon != null)
            {
                foreach (CalonHapus c in calon)
                {
                    string id = (c.Id ?? "").Trim();
                    string nama = (c.Nama ?? "").Trim();
                    DilewatiHapus d = new DilewatiHapus();
                    d.Id = id;
                    d.Nama = nama;

                    if (id.Length == 0) { d.Alasan = AlasanIdKosong; h.Dilewati.Add(d); continue; }
                    if (!terlihat.Add(id)) { d.Alasan = AlasanDobel; h.Dilewati.Add(d); continue; }
                    if (!idDiMesin.Contains(id)) { d.Alasan = AlasanTidakAda; h.Dilewati.Add(d); continue; }
                    if (c.Admin) { d.Alasan = AlasanAdmin; h.Dilewati.Add(d); continue; }
                    if (hanyaIdUji && !IdUji(id)) { d.Alasan = AlasanBukanIdUji; h.Dilewati.Add(d); continue; }
                    if (!c.AdaCadangan && !izinTanpaCadangan) { d.Alasan = AlasanTanpaCadangan; h.Dilewati.Add(d); continue; }

                    BarisHapus b = new BarisHapus();
                    b.Id = id;
                    b.Nama = nama;
                    b.AdaCadangan = c.AdaCadangan;
                    b.Tanda = c.AdaCadangan ? TandaSiap : TandaTanpaCadangan;
                    layak.Add(b);
                }
            }

            layak.Sort(delegate (BarisHapus p, BarisHapus q) { return Banding(p.Id, q.Id); });

            if (dicentang != null)
            {
                List<BarisHapus> pilih = new List<BarisHapus>();
                foreach (BarisHapus b in layak) { if (dicentang.Contains(b.Id)) { pilih.Add(b); } }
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

        // Konfirmasi kedua: pengguna mengetik nama mesin tujuan (aturan sama dengan kirim).
        public static bool CocokKonfirmasi(string diketik, string namaMesin)
        {
            return KirimMesinPilih.CocokKonfirmasi(diketik, namaMesin);
        }
    }
}
