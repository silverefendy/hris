using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace HrisDeviceTool.Data
{
    public class SnapRow
    {
        public string Mesin = "";
        public string Id = "";
        public string Nama = "";
        public string Diambil = "";
    }

    public class RencanaBaris
    {
        public string Id = "";
        public string NamaMaster = "";
        public string NamaMesin = "";
        public string Kategori = "";
    }

    public class RencanaMesin
    {
        public string Mesin = "";
        public bool AdaSnapshot;
        public string Diambil = "";
        public int UmurHari = -1;
        public bool Usang;
        public int DiMesin;
        public int Ditambah;
        public int Dihapus;
        public int Konflik;
        public int Sesuai;
        public int NamaBeda;
        public int DiLuarAturan;
        public int TidakDikenal;
        public List<RencanaBaris> Baris = new List<RencanaBaris>();
    }

    // Rencana kirim: membandingkan hasil aturan penempatan dengan snapshot user mesin.
    // Murni hitungan (tanpa database, tanpa jaringan, tanpa mesin).
    public static class PenempatanRencana
    {
        public const int BatasUsangHari = 7;
        public const string KatTambah = "Perlu ditambah";
        public const string KatSesuai = "Sudah sesuai";
        public const string KatNamaBeda = "Nama berbeda";
        public const string KatLuar = "Di mesin, tidak di aturan";
        public const string KatTakDikenal = "Tidak diketahui master";
        public const string KatHapus = "Perlu dihapus";
        public const string KatKonflik = "Konflik kirim/hapus";

        public static readonly string[] SemuaKategori = new string[] { KatTambah, KatHapus, KatKonflik, KatNamaBeda, KatLuar, KatTakDikenal, KatSesuai };

        // Huruf kecil, isi dalam kurung dibuang, spasi dirapikan.
        public static string Rapikan(string s)
        {
            if (s == null) { return ""; }
            string t = Regex.Replace(s, @"\([^)]*\)", " ");
            t = Regex.Replace(t, @"\s+", " ").Trim().ToLowerInvariant();
            return t;
        }

        static bool DaftarHapus(Dictionary<string, List<string>> peta, string id, string mesin)
        {
            List<string> l;
            if (peta == null || !peta.TryGetValue(id, out l)) { return false; }
            foreach (string m in l) { if (string.Equals(m, mesin, StringComparison.OrdinalIgnoreCase)) { return true; } }
            return false;
        }

        static int BandingId(string a, string b)
        {
            long x;
            long y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) { return x.CompareTo(y); }
            return string.CompareOrdinal(a, b);
        }

        static void Tambah(RencanaMesin rm, string id, string namaMaster, string namaMesin, string kat)
        {
            RencanaBaris b = new RencanaBaris();
            b.Id = id;
            b.NamaMaster = namaMaster;
            b.NamaMesin = namaMesin;
            b.Kategori = kat;
            rm.Baris.Add(b);
        }

        // perId: ID -> daftar mesin menurut aturan. namaMaster: ID -> nama di master user aktif.
        // snap: isi snapshot user mesin. daftarMesin: semua nama mesin.
        public static List<RencanaMesin> Hitung(Dictionary<string, List<string>> perId, Dictionary<string, string> namaMaster,
            List<SnapRow> snap, List<string> daftarMesin, DateTime sekarang, Dictionary<string, List<string>> perIdHapus = null, HashSet<string> konflik = null)
        {
            Dictionary<string, HashSet<string>> target = new Dictionary<string, HashSet<string>>();
            foreach (KeyValuePair<string, List<string>> kv in perId)
            {
                foreach (string m in kv.Value)
                {
                    string k = m.ToLowerInvariant();
                    HashSet<string> hs;
                    if (!target.TryGetValue(k, out hs)) { hs = new HashSet<string>(); target[k] = hs; }
                    hs.Add(kv.Key);
                }
            }
            Dictionary<string, List<SnapRow>> perMesin = new Dictionary<string, List<SnapRow>>();
            foreach (SnapRow s in snap)
            {
                string k = (s.Mesin ?? "").ToLowerInvariant();
                List<SnapRow> l;
                if (!perMesin.TryGetValue(k, out l)) { l = new List<SnapRow>(); perMesin[k] = l; }
                l.Add(s);
            }

            List<string> urut = new List<string>(daftarMesin);
            urut.Sort(StringComparer.OrdinalIgnoreCase);
            List<RencanaMesin> hasil = new List<RencanaMesin>();
            foreach (string nama in urut)
            {
                RencanaMesin rm = new RencanaMesin();
                rm.Mesin = nama;
                hasil.Add(rm);
                string kunci = nama.ToLowerInvariant();
                List<SnapRow> baris;
                if (!perMesin.TryGetValue(kunci, out baris) || baris.Count == 0) { continue; }
                rm.AdaSnapshot = true;
                rm.DiMesin = baris.Count;

                DateTime terbaru = DateTime.MinValue;
                foreach (SnapRow s in baris)
                {
                    DateTime d;
                    if (DateTime.TryParse(s.Diambil, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d > terbaru) { terbaru = d; }
                }
                if (terbaru != DateTime.MinValue)
                {
                    rm.Diambil = terbaru.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                    int umur = (int)Math.Floor((sekarang - terbaru).TotalDays);
                    if (umur < 0) { umur = 0; }
                    rm.UmurHari = umur;
                    rm.Usang = umur > BatasUsangHari;
                }
                else { rm.Usang = true; }

                HashSet<string> tset;
                if (!target.TryGetValue(kunci, out tset)) { tset = new HashSet<string>(); }
                HashSet<string> dimesin = new HashSet<string>();
                foreach (SnapRow s in baris)
                {
                    dimesin.Add(s.Id);
                    string master;
                    bool dikenal = namaMaster.TryGetValue(s.Id, out master);
                    if (master == null) { master = ""; }
                    string kat;
                    if (konflik != null && konflik.Contains(s.Id + "\u0001" + kunci)) { kat = KatKonflik; rm.Konflik++; }
                    else if (tset.Contains(s.Id))
                    {
                        if (master.Length == 0 || Rapikan(master) == Rapikan(s.Nama)) { kat = KatSesuai; rm.Sesuai++; }
                        else { kat = KatNamaBeda; rm.NamaBeda++; }
                    }
                    else if (DaftarHapus(perIdHapus, s.Id, nama)) { kat = KatHapus; rm.Dihapus++; }
                    else if (!dikenal) { kat = KatTakDikenal; rm.TidakDikenal++; }
                    else { kat = KatLuar; rm.DiLuarAturan++; }
                    Tambah(rm, s.Id, master, s.Nama ?? "", kat);
                }
                foreach (string id in tset)
                {
                    if (dimesin.Contains(id)) { continue; }
                    string nm;
                    if (!namaMaster.TryGetValue(id, out nm)) { nm = ""; }
                    Tambah(rm, id, nm, "", KatTambah);
                    rm.Ditambah++;
                }
                rm.Baris.Sort(delegate (RencanaBaris a, RencanaBaris b) { return BandingId(a.Id, b.Id); });
            }
            return hasil;
        }
    }
}