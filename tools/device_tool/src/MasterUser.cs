using System;
using System.Collections.Generic;
using System.Data.SQLite;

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

        public static MasterLaporan Hitung(SQLiteConnection c)
        {
            MasterLaporan lap = new MasterLaporan();

            Dictionary<string, List<string>> hris = new Dictionary<string, List<string>>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT dokumen, id_finger FROM karyawan_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string idf = r.IsDBNull(1) ? "" : Rapikan(Convert.ToString(r.GetValue(1)));
                    if (idf.Length == 0) { continue; }
                    List<string> daftar;
                    if (!hris.TryGetValue(idf, out daftar))
                    {
                        daftar = new List<string>();
                        hris[idf] = daftar;
                    }
                    daftar.Add(Convert.ToString(r.GetValue(0)));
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

                // Nama
                if (isi.Nama.Count == 0)
                {
                    konflik = true;
                    lap.KonflikNama++;
                    b.Catatan.Add("tanpa nama di semua mesin");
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
                        konflik = true;
                        lap.KonflikNama++;
                        string pilih = kunci[0];
                        foreach (string k in kunci)
                        {
                            if (hitung[k] > hitung[pilih] || (hitung[k] == hitung[pilih] && k.Length > pilih.Length)) { pilih = k; }
                        }
                        b.Nama = asli[pilih];
                        foreach (string k in kunci) { b.Varian.Add(asli[k]); }
                        b.Catatan.Add("nama berbeda (" + kunci.Count + " varian)");
                    }
                }

                // Privilege: bila berbeda, konflik dan usulan terendah
                if (isi.Privilege.Count > 0)
                {
                    int terendah = isi.Privilege[0];
                    bool beda = false;
                    foreach (int p in isi.Privilege)
                    {
                        if (p != isi.Privilege[0]) { beda = true; }
                        if (p < terendah) { terendah = p; }
                    }
                    b.Privilege = terendah;
                    if (beda)
                    {
                        konflik = true;
                        lap.KonflikPrivilege++;
                        List<int> pilihan = new List<int>();
                        foreach (int p in isi.Privilege)
                        {
                            if (!pilihan.Contains(p)) { pilihan.Add(p); }
                        }
                        pilihan.Sort();
                        List<string> teks = new List<string>();
                        foreach (int p in pilihan) { teks.Add(p.ToString()); }
                        b.Catatan.Add("privilege berbeda: " + string.Join(",", teks.ToArray()) + " (usulan terendah)");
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
                List<string> dok;
                if (hris.TryGetValue(id, out dok))
                {
                    if (dok.Count == 1)
                    {
                        b.Dokumen = dok[0];
                    }
                    else
                    {
                        konflik = true;
                        lap.KonflikHris++;
                        b.Catatan.Add("id_finger sama dipakai " + dok.Count + " dokumen HRIS");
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