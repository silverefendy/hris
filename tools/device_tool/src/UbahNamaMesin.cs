using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class CalonUbahNama
    {
        public string Id = "";
        public string NamaMesin = "";
        public string NamaMaster = "";
    }

    public class BarisUbahNama
    {
        public string Id = "";
        public string NamaMesin = "";
        public string NamaBaru = "";
    }

    public class DilewatiUbahNama
    {
        public string Id = "";
        public string Nama = "";
        public string Alasan = "";
    }

    public class HasilPilihUbahNama
    {
        public List<BarisUbahNama> Terpilih = new List<BarisUbahNama>();
        public List<BarisUbahNama> Tersisa = new List<BarisUbahNama>();
        public List<DilewatiUbahNama> Dilewati = new List<DilewatiUbahNama>();
        public bool MelebihiBatas;
        public int Batas;
    }

    // K3 tahap 1: memilih user yang namanya di mesin akan diselaraskan dengan master (dikonfirmasi).
    // Murni logika. Tidak menyentuh mesin, database, atau berkas.
    public static class UbahNamaPilih
    {
        public const int BatasBawaan = 20;
        public const int BatasMaks = 100;
        // Dugaan dari data (nama terpanjang di mesin tepat 24). Belum terbukti, jadi mudah diubah di sini.
        public const int MaksNamaMesin = 24;

        public const string AlasanIdKosong = "ID kosong";
        public const string AlasanDobel = "ID dobel di daftar";
        public const string AlasanTidakAda = "tidak ada di mesin";
        public const string AlasanNamaKosong = "nama master kosong";
        public const string AlasanSama = "nama sudah sama";
        public const string AlasanPanjang = "nama master lebih dari 24 huruf";
        public const string AlasanKontrol = "nama memuat karakter kontrol";

        // Nama untuk ditulis: spasi ganda dan tepi dirapikan.
        public static string Rapi(string s)
        {
            if (s == null) { return ""; }
            return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public static bool AdaKontrol(string s)
        {
            if (s == null) { return false; }
            foreach (char c in s) { if (c < ' ' || c == (char)127) { return true; } }
            return false;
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

        // idDiMesin WAJIB (hasil tarik ulang). Tanpa itu, perhitungan ditolak.
        public static HasilPilihUbahNama Susun(List<CalonUbahNama> calon, HashSet<string> idDiMesin, HashSet<string> dicentang, int batas)
        {
            if (idDiMesin == null) { throw new ArgumentNullException("idDiMesin", "Daftar ID di mesin wajib (tarik ulang dulu)."); }
            if (batas < 1 || batas > BatasMaks) { throw new ArgumentOutOfRangeException("batas", "Batas harus 1 sampai " + BatasMaks + "."); }

            HasilPilihUbahNama h = new HasilPilihUbahNama();
            h.Batas = batas;
            List<BarisUbahNama> layak = new List<BarisUbahNama>();
            HashSet<string> terlihat = new HashSet<string>();

            if (calon != null)
            {
                foreach (CalonUbahNama c in calon)
                {
                    string id = (c.Id ?? "").Trim();
                    DilewatiUbahNama d = new DilewatiUbahNama();
                    d.Id = id;
                    d.Nama = c.NamaMaster ?? "";
                    if (id.Length == 0) { d.Alasan = AlasanIdKosong; h.Dilewati.Add(d); continue; }
                    if (!terlihat.Add(id)) { d.Alasan = AlasanDobel; h.Dilewati.Add(d); continue; }
                    if (!idDiMesin.Contains(id)) { d.Alasan = AlasanTidakAda; h.Dilewati.Add(d); continue; }
                    string baru = Rapi(c.NamaMaster);
                    if (baru.Length == 0) { d.Alasan = AlasanNamaKosong; h.Dilewati.Add(d); continue; }
                    if (AdaKontrol(baru)) { d.Alasan = AlasanKontrol; h.Dilewati.Add(d); continue; }
                    if (baru.Length > MaksNamaMesin) { d.Alasan = AlasanPanjang; h.Dilewati.Add(d); continue; }
                    if (PenempatanRencana.Rapikan(baru) == PenempatanRencana.Rapikan(c.NamaMesin)) { d.Alasan = AlasanSama; h.Dilewati.Add(d); continue; }

                    BarisUbahNama b = new BarisUbahNama();
                    b.Id = id;
                    b.NamaMesin = (c.NamaMesin ?? "").Trim();
                    b.NamaBaru = baru;
                    layak.Add(b);
                }
            }
            layak.Sort(delegate (BarisUbahNama p, BarisUbahNama q) { return Banding(p.Id, q.Id); });

            if (dicentang != null)
            {
                List<BarisUbahNama> pilih = new List<BarisUbahNama>();
                foreach (BarisUbahNama b in layak) { if (dicentang.Contains(b.Id)) { pilih.Add(b); } }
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
    }

    public class HasilUbahNama
    {
        public string Id = "";
        public string NamaLama = "";
        public string NamaBaru = "";
        public string Pw = "";   // dibaca dari mesin lalu dikembalikan apa adanya. Tidak pernah dicatat
        public int Priv;
        public bool Aktif;
        public Dictionary<int, string> JariSebelum = new Dictionary<int, string>();
        public bool Ditulis;
        public bool Terverifikasi;
        public string Pesan = "";
        public bool Sukses { get { return Ditulis && Terverifikasi; } }
    }

    // K3 tahap 2: mengubah NAMA user yang sudah ada di SATU mesin. Privilege, password, status aktif,
    // dan sidik jari tidak diubah. Berhenti di galat pertama. Mesin yang dinonaktifkan selalu diaktifkan lagi.
    // Hasil hanya dipercaya bila Verifikasi diberi sambungan BARU.
    public static class UbahNamaTulis
    {
        static void Catat(Action<string> c, string s) { if (c != null) { c(s); } }

        static string Sha8(string t)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(t ?? ""));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 4; i++) { sb.Append(h[i].ToString("x2")); }
                return sb.ToString();
            }
        }

        // Tanda tangan tiap jari: panjang/hash. Dipanggil SETELAH SSR_GetUserInfo (terbukti perlu di mesin).
        static Dictionary<int, string> BacaJari(dynamic zk, string id)
        {
            Dictionary<int, string> d = new Dictionary<int, string>();
            for (int j = 0; j < 10; j++)
            {
                int f = 0;
                string t = "";
                int l = 0;
                bool ada = false;
                try { ada = zk.GetUserTmpExStr(1, id, j, ref f, ref t, ref l); } catch (Exception) { ada = false; }
                if (ada && !string.IsNullOrEmpty(t)) { d[j] = t.Length + "/" + Sha8(t); }
            }
            return d;
        }

        static bool JariSama(Dictionary<int, string> a, Dictionary<int, string> b)
        {
            if (a.Count != b.Count) { return false; }
            foreach (KeyValuePair<int, string> kv in a)
            {
                string v;
                if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) { return false; }
            }
            return true;
        }

        public static string Periksa(List<BarisUbahNama> daftar)
        {
            if (daftar == null || daftar.Count == 0) { return "Daftar ID kosong."; }
            if (daftar.Count > UbahNamaPilih.BatasMaks) { return "Daftar melebihi batas " + UbahNamaPilih.BatasMaks + " ID."; }
            HashSet<string> lihat = new HashSet<string>();
            foreach (BarisUbahNama b in daftar)
            {
                if (string.IsNullOrEmpty(b.Id)) { return "Ada ID kosong."; }
                if (!lihat.Add(b.Id)) { return "ID dobel: " + b.Id; }
                if (string.IsNullOrEmpty(b.NamaBaru)) { return "Nama kosong untuk ID " + b.Id; }
                if (b.NamaBaru.Length > UbahNamaPilih.MaksNamaMesin) { return "Nama lebih dari " + UbahNamaPilih.MaksNamaMesin + " huruf untuk ID " + b.Id; }
                if (UbahNamaPilih.AdaKontrol(b.NamaBaru)) { return "Nama memuat karakter kontrol untuk ID " + b.Id; }
            }
            return "";
        }

        public static List<HasilUbahNama> Ubah(object zkObj, List<BarisUbahNama> daftar, bool nonaktifkanMesin,
            Action<string> catat, out string galatBatch)
        {
            List<HasilUbahNama> hasil = new List<HasilUbahNama>();
            galatBatch = "";
            if (zkObj == null) { galatBatch = "Tidak ada sambungan ke mesin."; return hasil; }
            galatBatch = Periksa(daftar);
            if (galatBatch.Length > 0) { return hasil; }

            dynamic zk = zkObj;
            try { zk.ReadAllUserID(1); } catch (Exception) { }
            try { zk.ReadAllTemplate(1); } catch (Exception) { }

            // Fase 1: baca keadaan awal semua ID. Belum ada yang ditulis. Satu ID tidak ada = seluruh batch batal.
            foreach (BarisUbahNama b in daftar)
            {
                HasilUbahNama h = new HasilUbahNama();
                h.Id = b.Id;
                h.NamaBaru = b.NamaBaru;
                string n = "";
                string pw = "";
                int pv = 0;
                bool en = false;
                bool ada = false;
                try { ada = zk.SSR_GetUserInfo(1, b.Id, ref n, ref pw, ref pv, ref en); }
                catch (Exception ex) { galatBatch = "Gagal membaca user " + b.Id + ": " + ex.Message + ". Tidak ada yang diubah."; return new List<HasilUbahNama>(); }
                if (!ada) { galatBatch = "ID " + b.Id + " tidak ada di mesin. Tidak ada yang diubah."; return new List<HasilUbahNama>(); }
                h.NamaLama = n ?? "";
                h.Pw = pw ?? "";
                h.Priv = pv;
                h.Aktif = en;
                h.JariSebelum = BacaJari(zk, b.Id);
                hasil.Add(h);
            }

            // Fase 2: tulis.
            bool dinonaktifkan = false;
            try
            {
                if (nonaktifkanMesin)
                {
                    try { zk.EnableDevice(1, false); dinonaktifkan = true; } catch (Exception) { dinonaktifkan = false; }
                    Catat(catat, "Mesin dinonaktifkan: " + dinonaktifkan);
                }
                foreach (HasilUbahNama h in hasil)
                {
                    bool ok = false;
                    try { ok = zk.SSR_SetUserInfo(1, h.Id, h.NamaBaru, h.Pw, h.Priv, h.Aktif); }
                    catch (Exception ex) { h.Pesan = "galat saat menulis: " + ex.Message; Catat(catat, h.Id + ": " + h.Pesan); break; }
                    if (!ok)
                    {
                        int e = 0;
                        try { zk.GetLastError(ref e); } catch (Exception) { e = -1; }
                        h.Pesan = "mesin menolak, GetLastError=" + e;
                        Catat(catat, h.Id + ": " + h.Pesan);
                        break;
                    }
                    h.Ditulis = true;
                    Catat(catat, h.Id + ": nama [" + h.NamaLama + "] menjadi [" + h.NamaBaru + "] diterima mesin (belum terverifikasi); jari sebelum: " + h.JariSebelum.Count);
                }
                try { zk.RefreshData(1); } catch (Exception) { }
            }
            finally
            {
                if (dinonaktifkan)
                {
                    try { zk.EnableDevice(1, true); } catch (Exception) { Catat(catat, "PERINGATAN: gagal mengaktifkan mesin kembali!"); }
                }
            }
            return hasil;
        }

        // Beri sambungan BARU. Sukses bila nama, privilege, status aktif, dan seluruh jari sama dengan keadaan awal.
        public static void Verifikasi(object zkBaru, List<HasilUbahNama> hasil, Action<string> catat)
        {
            if (zkBaru == null || hasil == null) { return; }
            dynamic zk = zkBaru;
            try { zk.ReadAllUserID(1); } catch (Exception) { }
            try { zk.ReadAllTemplate(1); } catch (Exception) { }
            foreach (HasilUbahNama h in hasil)
            {
                if (!h.Ditulis) { continue; }
                string n = "";
                string pw = "";
                int pv = 0;
                bool en = false;
                bool ada = false;
                try { ada = zk.SSR_GetUserInfo(1, h.Id, ref n, ref pw, ref pv, ref en); }
                catch (Exception ex) { h.Pesan = "verifikasi gagal dibaca: " + ex.Message; continue; }
                if (!ada) { h.Pesan = "user TIDAK TERBACA di sambungan baru"; Catat(catat, h.Id + ": " + h.Pesan); continue; }
                Dictionary<int, string> jari = BacaJari(zk, h.Id);
                List<string> masalah = new List<string>();
                if ((n ?? "") != h.NamaBaru) { masalah.Add("nama di mesin [" + n + "]"); }
                if (pv != h.Priv) { masalah.Add("privilege " + h.Priv + " menjadi " + pv); }
                if (en != h.Aktif) { masalah.Add("status aktif berubah"); }
                if (!JariSama(h.JariSebelum, jari)) { masalah.Add("JARI BERBEDA: sebelum " + h.JariSebelum.Count + ", sesudah " + jari.Count); }
                if (masalah.Count == 0) { h.Terverifikasi = true; h.Pesan = "nama berubah, jari utuh (terbukti sambungan baru)"; }
                else { h.Pesan = string.Join("; ", masalah.ToArray()); }
                Catat(catat, h.Id + ": " + h.Pesan);
            }
        }
    }
}