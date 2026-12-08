using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

namespace UjiKirimTulis
{
    // Mesin tiruan: nama fungsi sama dengan SDK, tanpa perangkat sungguhan.
    public class FakeZk
    {
        public List<string> Panggilan = new List<string>();
        public HashSet<string> UserAda = new HashSet<string>();
        public Dictionary<string, string> Jari = new Dictionary<string, string>();
        public string GagalUserId = "";
        public string LemparUserId = "";
        public bool GagalJari;
        public bool Korup;

        public bool EnableDevice(int m, bool b) { Panggilan.Add("Enable:" + b); return true; }
        public bool RefreshData(int m) { Panggilan.Add("Refresh"); return true; }

        public bool SSR_GetUserInfo(int m, string id, ref string n, ref string pw, ref int pv, ref bool en)
        {
            bool ada = UserAda.Contains(id);
            n = ada ? "x" : "";
            return ada;
        }

        public bool SSR_SetUserInfo(int m, string id, string nama, string pw, int pv, bool en)
        {
            Panggilan.Add("SetUser:" + id);
            if (LemparUserId == id) { throw new InvalidOperationException("uji galat"); }
            if (GagalUserId == id) { return false; }
            UserAda.Add(id);
            return true;
        }

        public bool SetUserTmpExStr(int m, string id, int jari, int flag, string tmp)
        {
            Panggilan.Add("SetJari:" + id + ":" + jari);
            if (GagalJari) { return false; }
            Jari[id + "|" + jari] = Korup ? tmp + "X" : tmp;
            return true;
        }

        public bool GetUserTmpExStr(int m, string id, int jari, ref int flag, ref string tmp, ref int len)
        {
            string v;
            if (Jari.TryGetValue(id + "|" + jari, out v)) { tmp = v; len = v.Length; flag = 1; return true; }
            tmp = "";
            return false;
        }

        public bool GetLastError(ref int e) { e = 7; return true; }
    }

    static class Program
    {
        static int gagal = 0;
        static int total = 0;

        static void Cek(bool kondisi, string nama)
        {
            total++;
            if (kondisi) { Console.WriteLine("OK     " + nama); }
            else { gagal++; Console.WriteLine("GAGAL  " + nama); }
        }

        static BarisKirim B(string id)
        {
            BarisKirim b = new BarisKirim();
            b.Id = id;
            b.Nama = "Orang " + id;
            return b;
        }

        static JariKirim J(string id, int jari, string isi)
        {
            JariKirim j = new JariKirim();
            j.Id = id;
            j.Jari = jari;
            j.Flag = 1;
            j.Isi = isi;
            return j;
        }

        static List<BarisKirim> Dua()
        {
            List<BarisKirim> l = new List<BarisKirim>();
            l.Add(B("99901"));
            l.Add(B("99902"));
            return l;
        }

        static Dictionary<string, List<JariKirim>> JariDua()
        {
            Dictionary<string, List<JariKirim>> d = new Dictionary<string, List<JariKirim>>();
            d["99901"] = new List<JariKirim> { J("99901", 5, "TPL-A"), J("99901", 6, "TPL-B") };
            d["99902"] = new List<JariKirim> { J("99902", 5, "TPL-C"), J("99902", 6, "TPL-D") };
            return d;
        }

        static int Main(string[] args)
        {
            // T1 alur normal
            FakeZk z = new FakeZk();
            List<HasilTulisUser> h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(h.Count == 2 && h[0].Sukses && h[1].Sukses && h[0].JariCocok == 2 && h[1].JariCocok == 2, "T1 dua user dengan jari berhasil dan cocok");
            int iOff = z.Panggilan.IndexOf("Enable:False");
            Cek(iOff >= 0 && iOff < z.Panggilan.IndexOf("SetUser:99901"), "T1b mesin dinonaktifkan sebelum menulis");
            Cek(z.Panggilan[z.Panggilan.Count - 1] == "Enable:True", "T1c mesin diaktifkan kembali di akhir");

            // T2 user sudah ada tidak ditimpa
            z = new FakeZk();
            z.UserAda.Add("99901");
            h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(h[0].Dilewati && !z.Panggilan.Contains("SetUser:99901") && !z.Panggilan.Contains("SetJari:99901:5"), "T2 user yang sudah ada dilewati, tidak ditulis");
            Cek(h[1].Sukses, "T2b user berikutnya tetap diproses");

            // T3 jari gagal: batch berhenti, tidak ada rollback
            z = new FakeZk();
            z.GagalJari = true;
            h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(h[0].JariGagal == 1 && !h[0].Sukses, "T3 jari gagal dilaporkan");
            Cek(h[1].Pesan.Contains("tidak diproses") && !z.Panggilan.Contains("SetUser:99902"), "T3b batch berhenti, user berikutnya tidak disentuh");
            Cek(z.UserAda.Contains("99901"), "T3c tidak ada rollback atau penghapusan");
            Cek(z.Panggilan[z.Panggilan.Count - 1] == "Enable:True", "T3d mesin tetap diaktifkan kembali");

            // T4 user gagal dibuat
            z = new FakeZk();
            z.GagalUserId = "99901";
            h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(!h[0].UserDibuat && h[1].Pesan.Contains("tidak diproses"), "T4 user gagal dibuat, batch berhenti");

            // T5 baca ulang tidak cocok
            z = new FakeZk();
            z.Korup = true;
            h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(h[0].JariCocok == 0 && !h[0].Sukses, "T5 isi jari tidak cocok dianggap gagal");

            // T6 tanpa jari
            z = new FakeZk();
            h = KirimMesinTulis.Tulis(z, Dua(), null, null);
            bool adaJari = false;
            foreach (string p in z.Panggilan) { if (p.StartsWith("SetJari")) { adaJari = true; } }
            Cek(h[0].Sukses && h[1].Sukses && !adaJari, "T6 tanpa jari: hanya user dibuat");

            // T7 galat tak terduga tetap mengaktifkan mesin
            z = new FakeZk();
            z.LemparUserId = "99901";
            h = KirimMesinTulis.Tulis(z, Dua(), JariDua(), null);
            Cek(h[0].Pesan.StartsWith("galat") && z.Panggilan[z.Panggilan.Count - 1] == "Enable:True", "T7 galat tak terduga: mesin tetap diaktifkan kembali");

            // T8 daftar kosong
            z = new FakeZk();
            h = KirimMesinTulis.Tulis(z, new List<BarisKirim>(), null, null);
            Cek(h.Count == 0 && z.Panggilan.Count == 0, "T8 daftar kosong: tidak ada panggilan ke mesin");

            // T9 isi jari tidak masuk log
            z = new FakeZk();
            List<string> log = new List<string>();
            KirimMesinTulis.Tulis(z, Dua(), JariDua(), delegate (string s) { log.Add(s); });
            bool bocor = false;
            foreach (string s in log) { if (s.Contains("TPL-")) { bocor = true; } }
            Cek(log.Count > 0 && !bocor, "T9 isi jari tidak muncul di log");

            // T10 tidak ada fungsi penghapus di kode sumber
            if (args.Length > 0)
            {
                string kode = System.IO.File.ReadAllText(args[0]);
                string[] terlarang = { "Delete", "ClearData", "ClearAdmin", "ClearKeeperData", "Erase", "RestartDevice", "PowerOff" };
                bool ketemu = false;
                foreach (string k in terlarang) { if (kode.Contains(k)) { ketemu = true; Console.WriteLine("       ditemukan: " + k); } }
                Cek(!ketemu, "T10 kode sumber tidak memuat fungsi penghapus atau reset");
            }
            else { Cek(false, "T10 path kode sumber tidak diberikan"); }

            Console.WriteLine();
            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}