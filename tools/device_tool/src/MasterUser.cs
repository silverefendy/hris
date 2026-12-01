using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Text;

namespace HrisDeviceTool.Data
{
    public class MasterBaris
    {
        public string IdMesin;
        public string Nama;
        public int? Privilege;
        public string NomorKartu;
        public string Dokumen;
        public int JumlahMesin;
        public string Status;
        public string JenisNama = "";
        public List<string> Catatan = new List<string>();
        public List<string> Varian = new List<string>();
    }

    public class MasterLaporan
    {
        public int BarisUserMesin;
        public int IdBerbeda;
        public List<string> IdUji = new List<string>();
        public List<string> BukanAngka = new List<string>();
        public List<MasterBaris> Baris = new List<MasterBaris>();
        public int Siap;
        public int Konflik;
        public int KonflikNama;
        public int KonflikPrivilege;
        public int KonflikKartu;
        public int KonflikHris;
        public int TanpaHris;
        public int HrisTanpaMesin;
        public int NamaDariHris;
        public int NamaTandaBaca;
        public int NamaTypo;
        public int NamaMirip;
        public int NamaBeda;
    }

    // Menyusun calon master user dari snapshot mesin. Hanya membaca, tidak menulis apa pun.
    public static class MasterUser
    {
        public const long BatasUji = 99000;

        sealed class Isi
        {
            public List<string> Mesin = new List<string>();
            public List<string> Nama = new List<string>();
            public List<int> Privilege = new List<int>();
            public List<string> Kartu = new List<string>();
        }

        static string Rapikan(string s)
        {
            if (s == null) { return ""; }
            string[] bagian = s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", bagian);
        }

        static bool Angka(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 18) { return false; }
            foreach (char ch in s)
            {
                if (ch < '0' || ch > '9') { return false; }
            }
            return true;
        }

        static string Norm(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char ch in s)
            {
                if (char.IsLetterOrDigit(ch)) { b.Append(char.ToUpperInvariant(ch)); }
            }
            return b.ToString();
        }

        static int Jarak(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) { d[i, 0] = i; }
            for (int j = 0; j <= b.Length; j++) { d[0, j] = j; }
            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int c = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + c);
                }
            }
            return d[a.Length, b.Length];
        }

        // Benar bila semua kunci adalah awalan dari kunci terpanjang.
        static bool Rantai(List<string> kunci)
        {
            string panjang = kunci[0];
            foreach (string k in kunci)
            {
                if (k.Length > panjang.Length) { panjang = k; }
            }
            foreach (string k in kunci)
            {
                if (!panjang.StartsWith(k, StringComparison.Ordinal)) { return false; }
            }
            return true;
        }

        public static MasterLaporan Hitung(SQLiteConnection c)
        {
            MasterLaporan lap = new MasterLaporan();

            Dictionary<string, List<string>> hris = new Dictionary<string, List<string>>();
            Dictionary<string, string> hrisNama = new Dictionary<string, string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT dokumen, id_finger, nama FROM karyawan_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string dok = Convert.ToString(r.GetValue(0));
                    hrisNama[dok] = r.IsDBNull(2) ? "" : Rapikan(Convert.ToString(r.GetValue(2)));
                    string idf = r.IsDBNull(1) ? "" : Rapikan(Convert.ToString(r.GetValue(1)));
                    if (idf.Length == 0) { continue; }
                    List<string> daftar;
                    if (!hris.TryGetValue(idf, out daftar))
                    {
                        daftar = new List<string>();
                        hris[idf] = daftar;
                    }
                    daftar.Add(dok);
                }
            }

            Dictionary<string, Isi> peta = new Dictionary<string, Isi>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT mesin, id_mesin, nama, privilege, nomor_kartu FROM user_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lap.BarisUserMesin++;
                    string id = r.IsDBNull(1) ? "" : Rapikan(Convert.ToString(r.GetValue(1)));
                    if (id.Length == 0) { continue; }
                    Isi isi;
                    if (!peta.TryGetValue(id, out isi))
                    {
                        isi = new Isi();
                        peta[id] = isi;
                    }
                    string mesin = r.IsDBNull(0) ? "" : Convert.ToString(r.GetValue(0));
                    if (!isi.Mesin.Contains(mesin)) { isi.Mesin.Add(mesin); }
                    string nama = r.IsDBNull(2) ? "" : Rapikan(Convert.ToString(r.GetValue(2)));
                    if (nama.Length > 0) { isi.Nama.Add(nama); }
                    if (!r.IsDBNull(3)) { isi.Privilege.Add(Convert.ToInt32(r.GetValue(3))); }
                    string kartu = r.IsDBNull(4) ? "" : Rapikan(Convert.ToString(r.GetValue(4)));
                    if (kartu.Length > 0 && kartu != "0") { isi.Kartu.Add(kartu); }
                }
            }

            lap.IdBerbeda = peta.Count;
            List<string> ids = new List<string>(peta.Keys);
            ids.Sort(delegate(string a, string b)
            {
                if (Angka(a) && Angka(b)) { return long.Parse(a).CompareTo(long.Parse(b)); }
                return string.CompareOrdinal(a, b);
            });

            foreach (string id in ids)
            {
                Isi isi = peta[id];
                if (!Angka(id))
                {
                    lap.BukanAngka.Add(id + " (" + string.Join(", ", isi.Mesin.ToArray()) + ")");
                    continue;
                }
                if (long.Parse(id) >= BatasUji)
                {
                    lap.IdUji.Add(id);
                    continue;
                }

                MasterBaris b = new MasterBaris();
                b.IdMesin = id;
                b.JumlahMesin = isi.Mesin.Count;
                bool konflik = false;

                List<string> dokHris;
                bool adaHris = hris.TryGetValue(id, out dokHris);

                // Nama
                if (isi.Nama.Count == 0)
                {
                    string namaHris = null;
                    if (adaHris && dokHris.Count == 1 && hrisNama.ContainsKey(dokHris[0])) { namaHris = hrisNama[dokHris[0]]; }
                    if (!string.IsNullOrEmpty(namaHris))
                    {
                        b.Nama = namaHris;
                        lap.NamaDariHris++;
                        b.Catatan.Add("nama dari HRIS (tanpa nama di mesin)");
                    }
                    else
                    {
                        konflik = true;
                        lap.KonflikNama++;
                        b.Catatan.Add("tanpa nama di semua mesin");
                    }
                }
                else
                {
                    List<string> kunci = new List<string>();
                    Dictionary<string, int> hitung = new Dictionary<string, int>();
                    Dictionary<string, string> asli = new Dictionary<string, string>();
                    foreach (string n in isi.Nama)
                    {
                        string k = n.ToUpperInvariant();
                        if (!hitung.ContainsKey(k))
                        {
                            hitung[k] = 0;
                            asli[k] = n;
                            kunci.Add(k);
                        }
                        hitung[k] = hitung[k] + 1;
                    }
                    string panjang = kunci[0];
                    foreach (string k in kunci)
                    {
                        if (k.Length > panjang.Length) { panjang = k; }
                    }
                    bool terpotong = true;
                    foreach (string k in kunci)
                    {
                        if (!panjang.StartsWith(k, StringComparison.Ordinal)) { terpotong = false; }
                    }
                    if (terpotong)
                    {
                        b.Nama = asli[panjang];
                        if (kunci.Count > 1) { b.Catatan.Add("nama terpotong di sebagian mesin, dipakai yang terpanjang"); }
                    }
                    else
                    {
                        string pilih = kunci[0];
                        foreach (string k in kunci)
                        {
                            if (hitung[k] > hitung[pilih] || (hitung[k] == hitung[pilih] && k.Length > pilih.Length)) { pilih = k; }
                        }
                        b.Nama = asli[pilih];
                        foreach (string k in kunci) { b.Varian.Add(asli[k]); }

                        List<string> nk = new List<string>();
                        foreach (string k in kunci)
                        {
                            string x = Norm(k);
                            if (!nk.Contains(x)) { nk.Add(x); }
                        }
                        if (nk.Count == 1 || Rantai(nk))
                        {
                            b.JenisNama = "tanda_baca";
                            lap.NamaTandaBaca++;
                            b.Catatan.Add("nama beda tanda baca/spasi, dipakai varian terbanyak");
                        }
                        else
                        {
                            int min = int.MaxValue;
                            for (int i = 0; i < nk.Count; i++)
                            {
                                for (int j = i + 1; j < nk.Count; j++) { min = Math.Min(min, Jarak(nk[i], nk[j])); }
                            }
                            if (min <= 2) { b.JenisNama = "typo"; lap.NamaTypo++; }
                            else if (min <= 5) { b.JenisNama = "mirip"; lap.NamaMirip++; }
                            else { b.JenisNama = "beda_total"; lap.NamaBeda++; }
                            konflik = true;
                            lap.KonflikNama++;
                            b.Catatan.Add("nama berbeda (" + b.JenisNama + ", " + kunci.Count + " varian)");
                        }
                    }
                }

                // Privilege: mayoritas; seri jatuh ke terendah; bila berbeda tetap konflik
                if (isi.Privilege.Count > 0)
                {
                    Dictionary<int, int> cp = new Dictionary<int, int>();
                    foreach (int p in isi.Privilege)
                    {
                        int n;
                        cp.TryGetValue(p, out n);
                        cp[p] = n + 1;
                    }
                    int pilihP = isi.Privilege[0];
                    int maks = 0;
                    foreach (KeyValuePair<int, int> kv in cp)
                    {
                        if (kv.Value > maks || (kv.Value == maks && kv.Key < pilihP))
                        {
                            maks = kv.Value;
                            pilihP = kv.Key;
                        }
                    }
                    b.Privilege = pilihP;
                    if (cp.Count > 1)
                    {
                        konflik = true;
                        lap.KonflikPrivilege++;
                        List<int> urut = new List<int>(cp.Keys);
                        urut.Sort();
                        List<string> teks = new List<string>();
                        foreach (int p in urut) { teks.Add(p + " (" + cp[p] + " mesin)"); }
                        b.Catatan.Add("privilege berbeda: " + string.Join(", ", teks.ToArray()) + "; usulan " + pilihP + " (mayoritas, seri = terendah)");
                    }
                }

                // Nomor kartu
                if (isi.Kartu.Count > 0)
                {
                    string terkecil = isi.Kartu[0];
                    bool beda = false;
                    foreach (string k in isi.Kartu)
                    {
                        if (k != isi.Kartu[0]) { beda = true; }
                        if (string.CompareOrdinal(k, terkecil) < 0) { terkecil = k; }
                    }
                    b.NomorKartu = terkecil;
                    if (beda)
                    {
                        konflik = true;
                        lap.KonflikKartu++;
                        b.Catatan.Add("nomor kartu berbeda antar mesin");
                    }
                }

                // Dokumen HRIS
                if (adaHris)
                {
                    if (dokHris.Count == 1)
                    {
                        b.Dokumen = dokHris[0];
                    }
                    else
                    {
                        konflik = true;
                        lap.KonflikHris++;
                        b.Catatan.Add("id_finger sama dipakai " + dokHris.Count + " dokumen HRIS");
                    }
                }
                else
                {
                    lap.TanpaHris++;
                    b.Catatan.Add("belum ada di HRIS");
                }

                b.Status = konflik ? "konflik" : "siap";
                if (konflik) { lap.Konflik++; } else { lap.Siap++; }
                lap.Baris.Add(b);
            }

            foreach (string kunciHris in hris.Keys)
            {
                if (!peta.ContainsKey(kunciHris)) { lap.HrisTanpaMesin++; }
            }
            return lap;
        }
    }
}