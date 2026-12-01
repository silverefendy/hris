using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Text;

public static class DiagMaster
{
    sealed class Baris { public string Mesin; public string Nama; public int Priv; public bool AdaPriv; public string Kartu; }

    static string Rapi(string s)
    {
        if (s == null) { return ""; }
        return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }

    static string Norm(string s)
    {
        StringBuilder b = new StringBuilder();
        foreach (char ch in s) { if (char.IsLetterOrDigit(ch)) { b.Append(char.ToUpperInvariant(ch)); } }
        return b.ToString();
    }

    static bool Angka(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 18) { return false; }
        foreach (char ch in s) { if (ch < '0' || ch > '9') { return false; } }
        return true;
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

    static bool Rantai(List<string> k)
    {
        string p = k[0];
        foreach (string x in k) { if (x.Length > p.Length) { p = x; } }
        foreach (string x in k) { if (!p.StartsWith(x, StringComparison.Ordinal)) { return false; } }
        return true;
    }

    static void Judul(string t) { Console.WriteLine(); Console.WriteLine("== " + t); }

    static string Gabung(List<string> l, int maks)
    {
        List<string> h = new List<string>();
        for (int i = 0; i < l.Count && i < maks; i++) { h.Add(l[i]); }
        return string.Join(", ", h.ToArray()) + (l.Count > maks ? " ... (+" + (l.Count - maks) + ")" : "");
    }

    public static int Main(string[] args)
    {
        string berkas = args.Length > 0 ? args[0] : "";
        if (berkas.Length == 0 || !File.Exists(berkas)) { Console.WriteLine("Database tidak ditemukan."); return 1; }
        using (SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;Read Only=True;Default Timeout=10;"))
        {
            c.Open();
            List<string> mesinList = new List<string>();
            Dictionary<string, List<Baris>> peta = new Dictionary<string, List<Baris>>();
            long kartuIsi = 0, kartuNol = 0, kartuNull = 0, total = 0;
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT mesin, id_mesin, nama, privilege, nomor_kartu FROM user_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    total++;
                    Baris b = new Baris();
                    b.Mesin = r.IsDBNull(0) ? "" : Convert.ToString(r.GetValue(0));
                    if (!mesinList.Contains(b.Mesin)) { mesinList.Add(b.Mesin); }
                    string id = r.IsDBNull(1) ? "" : Rapi(Convert.ToString(r.GetValue(1)));
                    b.Nama = r.IsDBNull(2) ? "" : Rapi(Convert.ToString(r.GetValue(2)));
                    b.AdaPriv = !r.IsDBNull(3);
                    if (b.AdaPriv) { b.Priv = Convert.ToInt32(r.GetValue(3)); }
                    b.Kartu = r.IsDBNull(4) ? "" : Rapi(Convert.ToString(r.GetValue(4)));
                    if (r.IsDBNull(4)) { kartuNull++; } else if (b.Kartu == "0" || b.Kartu.Length == 0) { kartuNol++; } else { kartuIsi++; }
                    if (id.Length == 0) { continue; }
                    List<Baris> l;
                    if (!peta.TryGetValue(id, out l)) { l = new List<Baris>(); peta[id] = l; }
                    l.Add(b);
                }
            }
            mesinList.Sort(StringComparer.Ordinal);
            Dictionary<string, string> kode = new Dictionary<string, string>();
            for (int i = 0; i < mesinList.Count; i++) { kode[mesinList[i]] = "M" + (i + 1); }

            Judul("A. Nomor kartu (semua baris user_mesin)");
            Console.WriteLine("total " + total + " | terisi " + kartuIsi + " | 0/kosong " + kartuNol + " | NULL " + kartuNull);

            Judul("B. Per mesin: baris, nama kosong, privilege > 0, kartu terisi");
            foreach (string m in mesinList)
            {
                int n = 0, kosong = 0, pr = 0, kt = 0;
                foreach (KeyValuePair<string, List<Baris>> kv in peta)
                {
                    foreach (Baris b in kv.Value)
                    {
                        if (b.Mesin != m) { continue; }
                        n++;
                        if (b.Nama.Length == 0) { kosong++; }
                        if (b.AdaPriv && b.Priv > 0) { pr++; }
                        if (b.Kartu.Length > 0 && b.Kartu != "0") { kt++; }
                    }
                }
                Console.WriteLine(kode[m] + " | baris " + n + " | nama kosong " + kosong + " | priv>0 " + pr + " | kartu " + kt);
            }

            List<string> ids = new List<string>(peta.Keys);
            ids.Sort(delegate(string a, string b) { if (Angka(a) && Angka(b)) { return long.Parse(a).CompareTo(long.Parse(b)); } return string.CompareOrdinal(a, b); });

            Judul("C. ID tanpa nama di semua mesin (ID < 99000)");
            Dictionary<string, int> sebar = new Dictionary<string, int>();
            List<string> kosongIds = new List<string>();
            foreach (string id in ids)
            {
                if (!Angka(id) || long.Parse(id) >= 99000) { continue; }
                bool semua = true;
                foreach (Baris b in peta[id]) { if (b.Nama.Length > 0) { semua = false; } }
                if (!semua) { continue; }
                kosongIds.Add(id);
                List<string> ms = new List<string>();
                foreach (Baris b in peta[id]) { string k = kode[b.Mesin]; if (!ms.Contains(k)) { ms.Add(k); } }
                ms.Sort(StringComparer.Ordinal);
                string kunci = string.Join("+", ms.ToArray());
                int v; sebar.TryGetValue(kunci, out v); sebar[kunci] = v + 1;
            }
            Console.WriteLine("jumlah " + kosongIds.Count + " | ID: " + Gabung(kosongIds, 60));
            foreach (KeyValuePair<string, int> kv in sebar) { Console.WriteLine("  di mesin " + kv.Key + " : " + kv.Value); }

            Judul("D. Klasifikasi konflik nama (ID saja)");
            string[] namaKat = { "hanya beda tanda baca/spasi", "terpotong setelah tanda baca dibuang", "mirip (typo, jarak <= 2)", "agak mirip (jarak 3-5)", "beda total (jarak > 5)" };
            List<string>[] kat = new List<string>[5];
            for (int i = 0; i < 5; i++) { kat[i] = new List<string>(); }
            foreach (string id in ids)
            {
                if (!Angka(id) || long.Parse(id) >= 99000) { continue; }
                List<string> kunci = new List<string>();
                foreach (Baris b in peta[id]) { if (b.Nama.Length > 0) { string k = b.Nama.ToUpperInvariant(); if (!kunci.Contains(k)) { kunci.Add(k); } } }
                if (kunci.Count < 2 || Rantai(kunci)) { continue; }
                List<string> nk = new List<string>();
                foreach (string k in kunci) { string x = Norm(k); if (!nk.Contains(x)) { nk.Add(x); } }
                int idx;
                if (nk.Count == 1) { idx = 0; }
                else if (Rantai(nk)) { idx = 1; }
                else
                {
                    int min = int.MaxValue;
                    for (int i = 0; i < nk.Count; i++) { for (int j = i + 1; j < nk.Count; j++) { min = Math.Min(min, Jarak(nk[i], nk[j])); } }
                    idx = min <= 2 ? 2 : (min <= 5 ? 3 : 4);
                }
                kat[idx].Add(id);
            }
            for (int i = 0; i < 5; i++) { Console.WriteLine(namaKat[i] + " : " + kat[i].Count + " | " + Gabung(kat[i], 40)); }

            Judul("E. Konflik privilege (privilege per mesin)");
            foreach (string id in ids)
            {
                if (!Angka(id) || long.Parse(id) >= 99000) { continue; }
                List<int> ps = new List<int>();
                foreach (Baris b in peta[id]) { if (b.AdaPriv && !ps.Contains(b.Priv)) { ps.Add(b.Priv); } }
                if (ps.Count < 2) { continue; }
                List<string> t = new List<string>();
                foreach (Baris b in peta[id]) { if (b.AdaPriv) { t.Add(kode[b.Mesin] + ":" + b.Priv); } }
                t.Sort(StringComparer.Ordinal);
                Console.WriteLine(id + " | " + string.Join(" ", t.ToArray()));
            }

            Judul("F. karyawan_hris vs mesin");
            HashSet<string> adaMesin = new HashSet<string>(peta.Keys);
            Dictionary<string, int> semuaStatus = new Dictionary<string, int>();
            Dictionary<string, int> tanpaMesin = new Dictionary<string, int>();
            Dictionary<string, int> tanpaMesinBukanAngka = new Dictionary<string, int>();
            HashSet<string> idHris = new HashSet<string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_finger, status FROM karyawan_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string idf = r.IsDBNull(0) ? "" : Rapi(Convert.ToString(r.GetValue(0)));
                    string st = r.IsDBNull(1) ? "(kosong)" : Convert.ToString(r.GetValue(1));
                    int v; semuaStatus.TryGetValue(st, out v); semuaStatus[st] = v + 1;
                    if (idf.Length == 0) { int w; tanpaMesin.TryGetValue("(id_finger kosong) " + st, out w); tanpaMesin["(id_finger kosong) " + st] = w + 1; continue; }
                    idHris.Add(idf);
                    if (!adaMesin.Contains(idf))
                    {
                        string k = (Angka(idf) ? "angka " : "bukan angka ") + st;
                        int w; tanpaMesin.TryGetValue(k, out w); tanpaMesin[k] = w + 1;
                    }
                }
            }
            foreach (KeyValuePair<string, int> kv in semuaStatus) { Console.WriteLine("HRIS status " + kv.Key + " : " + kv.Value); }
            foreach (KeyValuePair<string, int> kv in tanpaMesin) { Console.WriteLine("HRIS tanpa user mesin / " + kv.Key + " : " + kv.Value); }

            int tanpaHris = 0, tanpaHrisBanyak = 0;
            List<string> sampel = new List<string>();
            foreach (string id in ids)
            {
                if (!Angka(id) || long.Parse(id) >= 99000) { continue; }
                if (idHris.Contains(id)) { continue; }
                tanpaHris++;
                if (peta[id].Count >= 3) { tanpaHrisBanyak++; }
                if (sampel.Count < 20) { sampel.Add(id); }
            }
            Console.WriteLine("Calon master tanpa HRIS: " + tanpaHris + " | yang ada di >= 3 mesin: " + tanpaHrisBanyak);
            Console.WriteLine("Sampel ID: " + string.Join(", ", sampel.ToArray()));
        }
        return 0;
    }
}