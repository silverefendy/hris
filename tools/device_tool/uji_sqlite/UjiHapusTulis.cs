using System;
using System.Collections.Generic;
using HrisDeviceTool;

namespace UjiHapusTulis
{
    public class FakeZk
    {
        public List<string> Panggilan = new List<string>();
        public HashSet<string> UserAda = new HashSet<string>();
        public Dictionary<string, string> Jari = new Dictionary<string, string>();
        public string GagalHapusId = "";
        public string LemparHapusId = "";
        public string PuraPuraHapusId = "";   // mengembalikan true tetapi user tetap ada
        public bool EnableGagal;

        public bool EnableDevice(int m, bool b) { Panggilan.Add("Enable:" + b); if (EnableGagal && b) { throw new Exception("x"); } return true; }
        public bool RefreshData(int m) { Panggilan.Add("Refresh"); return true; }
        public bool SSR_GetUserInfo(int m, string id, ref string n, ref string pw, ref int pv, ref bool en)
        { bool ada = UserAda.Contains(id); n = ada ? "x" : ""; return ada; }
        public bool SSR_DeleteEnrollData(int m, string id, int tipe)
        {
            Panggilan.Add("Hapus:" + id + ":" + tipe);
            if (LemparHapusId == id) { throw new InvalidOperationException("uji galat"); }
            if (GagalHapusId == id) { return false; }
            if (PuraPuraHapusId == id) { return true; }
            UserAda.Remove(id);
            List<string> k = new List<string>();
            foreach (string key in Jari.Keys) { if (key.StartsWith(id + "|")) { k.Add(key); } }
            foreach (string key in k) { Jari.Remove(key); }
            return true;
        }
        public bool GetLastError(ref int e) { e = 7; return true; }
    }

    static class Program
    {
        static int gagal = 0, total = 0;
        static void Cek(bool k, string nama)
        { total++; if (k) { Console.WriteLine("OK     " + nama); } else { gagal++; Console.WriteLine("GAGAL  " + nama); } }
        static List<string> L(params string[] a) { return new List<string>(a); }
        static string Gabung(List<string> p) { return string.Join(",", p.ToArray()); }
        static FakeZk Mesin(params string[] ids)
        { FakeZk z = new FakeZk(); foreach (string i in ids) { z.UserAda.Add(i); z.Jari[i + "|9"] = "isi"; } return z; }

        static int Main()
        {
            string g; List<HasilHapusUser> h; FakeZk z;

            z = Mesin("99901", "99902", "12345");
            h = HapusMesinTulis.Hapus(z, L("99901", "99902"), true, true, null, out g);
            Cek(g == "" && h.Count == 2 && h[0].Dihapus && h[1].Dihapus, "dua ID uji dihapus");
            Cek(Gabung(z.Panggilan) == "Enable:False,Hapus:99901:12,Hapus:99902:12,Refresh,Enable:True", "urutan panggilan benar: " + Gabung(z.Panggilan));
            Cek(!z.Jari.ContainsKey("99901|9") && !z.Jari.ContainsKey("99902|9") && z.Jari.ContainsKey("12345|9") && z.UserAda.Contains("12345"), "jari ikut terhapus, user dan jari lain utuh");
            Cek(!h[0].Terverifikasi, "belum terverifikasi sebelum sambungan baru");
            HapusMesinTulis.Verifikasi(Mesin("12345"), h, null);
            Cek(h[0].Sukses && h[1].Sukses, "verifikasi sambungan baru: sukses");

            z = Mesin("99901");
            h = HapusMesinTulis.Hapus(z, L("99901"), true, false, null, out g);
            Cek(Gabung(z.Panggilan) == "Hapus:99901:12,Refresh", "tanpa nonaktifkan: tidak ada Enable: " + Gabung(z.Panggilan));

            z = Mesin("99901", "99902", "99903"); z.GagalHapusId = "99902";
            h = HapusMesinTulis.Hapus(z, L("99901", "99902", "99903"), true, true, null, out g);
            Cek(h.Count == 2 && h[0].Dihapus && !h[1].Dihapus && h[1].Pesan.Contains("GetLastError=7"), "berhenti di galat pertama");
            Cek(!Gabung(z.Panggilan).Contains("99903") && z.Panggilan[z.Panggilan.Count - 1] == "Enable:True", "ID ketiga tidak disentuh, mesin diaktifkan lagi");

            z = Mesin("99901", "99902"); z.LemparHapusId = "99901";
            h = HapusMesinTulis.Hapus(z, L("99901", "99902"), true, true, null, out g);
            Cek(h.Count == 1 && !h[0].Dihapus && h[0].Pesan.Contains("uji galat"), "exception ditangkap, berhenti");
            Cek(z.Panggilan[z.Panggilan.Count - 1] == "Enable:True", "mesin diaktifkan lagi setelah exception");

            z = Mesin("12345", "99901");
            h = HapusMesinTulis.Hapus(z, L("99901", "12345"), true, true, null, out g);
            Cek(g.Contains("bukan ID uji") && h.Count == 0 && z.Panggilan.Count == 0, "ID non-uji menolak SELURUH daftar, mesin tak disentuh");
            h = HapusMesinTulis.Hapus(z, L("12345"), false, true, null, out g);
            Cek(g == "" && h.Count == 1 && h[0].Dihapus, "hanyaIdUji=false mengizinkan (untuk tahap lanjut)");

            z = Mesin("99901");
            h = HapusMesinTulis.Hapus(z, L("99901", "99901"), true, true, null, out g);
            Cek(g.Contains("dobel") && z.Panggilan.Count == 0, "ID dobel ditolak");
            h = HapusMesinTulis.Hapus(z, new List<string>(), true, true, null, out g);
            Cek(g.Contains("kosong") && z.Panggilan.Count == 0, "daftar kosong ditolak");
            h = HapusMesinTulis.Hapus(z, L("99901", ""), true, true, null, out g);
            Cek(g.Contains("kosong") && z.Panggilan.Count == 0, "ID kosong ditolak");
            h = HapusMesinTulis.Hapus(null, L("99901"), true, true, null, out g);
            Cek(g.Contains("sambungan") && h.Count == 0, "tanpa sambungan ditolak");

            List<string> banyak = new List<string>();
            for (int i = 0; i < 101; i++) { banyak.Add("999" + (i < 10 ? "0" : "") + i.ToString()); }
            Cek(HapusMesinTulis.Periksa(banyak, true).Contains("batas"), "101 ID melebihi batas");
            banyak.RemoveAt(100);
            Cek(HapusMesinTulis.Periksa(banyak, true) == "", "100 ID masih boleh");

            z = Mesin("99901"); z.PuraPuraHapusId = "99901";
            h = HapusMesinTulis.Hapus(z, L("99901"), true, true, null, out g);
            HapusMesinTulis.Verifikasi(z, h, null);
            Cek(h[0].Dihapus && !h[0].Terverifikasi && !h[0].Sukses && h[0].Pesan.Contains("MASIH ADA"), "mesin bilang true tapi user masih ada: tidak dianggap sukses");

            z = Mesin("99901"); z.EnableGagal = true;
            List<string> log = new List<string>();
            h = HapusMesinTulis.Hapus(z, L("99901"), true, true, delegate(string s) { log.Add(s); }, out g);
            Cek(log.Exists(delegate(string s) { return s.Contains("PERINGATAN"); }), "gagal mengaktifkan kembali dilaporkan");

            Cek(HapusMesinTulis.IdUji("99901") && HapusMesinTulis.IdUji("99999") && !HapusMesinTulis.IdUji("9990") && !HapusMesinTulis.IdUji("999012") && !HapusMesinTulis.IdUji("99a01") && !HapusMesinTulis.IdUji("10999") && !HapusMesinTulis.IdUji(null), "IdUji");

            Console.WriteLine("Lulus: " + (total - gagal) + "  Gagal: " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}
