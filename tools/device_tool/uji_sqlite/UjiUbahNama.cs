using System;
using System.Collections.Generic;
using System.IO;
using HrisDeviceTool;

namespace UjiUbahNama
{
    public class FakeZk
    {
        public List<string> Panggilan = new List<string>();
        public Dictionary<string, string[]> User = new Dictionary<string, string[]>();   // id -> {nama, pw, priv, aktif}
        public Dictionary<string, string> Jari = new Dictionary<string, string>();       // "id|j" -> isi
        public string GagalSetId = "";
        public string LemparSetId = "";
        public bool SetMerusakJari;
        public string PwDiterima = "";
        public bool EnableGagal;

        public void Tambah(string id, string nama, string pw, int priv, string jari9)
        {
            User[id] = new string[] { nama, pw, priv.ToString(), "1" };
            if (jari9 != null) { Jari[id + "|9"] = jari9; }
        }

        public bool EnableDevice(int m, bool b) { Panggilan.Add("Enable:" + b); if (EnableGagal && b) { throw new Exception("x"); } return true; }
        public bool RefreshData(int m) { Panggilan.Add("Refresh"); return true; }
        public bool ReadAllUserID(int m) { Panggilan.Add("ReadUser"); return true; }
        public bool ReadAllTemplate(int m) { Panggilan.Add("ReadTmpl"); return true; }
        public bool SSR_GetUserInfo(int m, string id, ref string n, ref string pw, ref int pv, ref bool en)
        {
            string[] u;
            if (!User.TryGetValue(id, out u)) { n = ""; pw = ""; pv = 0; en = false; return false; }
            n = u[0]; pw = u[1]; pv = int.Parse(u[2]); en = u[3] == "1";
            return true;
        }
        public bool SSR_SetUserInfo(int m, string id, string nama, string pw, int priv, bool en)
        {
            Panggilan.Add("Set:" + id + ":" + nama);
            if (LemparSetId == id) { throw new InvalidOperationException("uji galat"); }
            if (GagalSetId == id) { return false; }
            PwDiterima = pw;
            User[id] = new string[] { nama, pw, priv.ToString(), en ? "1" : "0" };
            if (SetMerusakJari) { Jari.Remove(id + "|9"); }
            return true;
        }
        public bool GetUserTmpExStr(int m, string id, int j, ref int flag, ref string isi, ref int len)
        {
            string v;
            if (!Jari.TryGetValue(id + "|" + j, out v)) { isi = ""; len = 0; return false; }
            flag = 1; isi = v; len = v.Length; return true;
        }
        public bool GetLastError(ref int e) { e = 7; return true; }
    }

    static class Program
    {
        static int gagal = 0, total = 0;
        static void Cek(bool k, string nama)
        { total++; if (k) { Console.WriteLine("OK     " + nama); } else { gagal++; Console.WriteLine("GAGAL  " + nama); } }
        static string Gabung(List<string> p) { return string.Join(",", p.ToArray()); }
        static CalonUbahNama C(string id, string mesin, string master)
        { CalonUbahNama c = new CalonUbahNama(); c.Id = id; c.NamaMesin = mesin; c.NamaMaster = master; return c; }
        static BarisUbahNama B(string id, string baru)
        { BarisUbahNama b = new BarisUbahNama(); b.Id = id; b.NamaBaru = baru; return b; }
        static HashSet<string> S(params string[] a) { return new HashSet<string>(a); }
        static List<BarisUbahNama> L(params BarisUbahNama[] a) { return new List<BarisUbahNama>(a); }

        static int Main(string[] args)
        {
            string g; List<HasilUbahNama> h; FakeZk z;

            // ---- Pemilihan ----
            List<CalonUbahNama> calon = new List<CalonUbahNama>();
            calon.Add(C("11992", "", "Supadli"));
            calon.Add(C("453", "AHMAD TAUFIK NST", "Ahmad Taufik Nasution"));
            calon.Add(C("100", "Sama Persis", "SAMA  persis (x)"));
            calon.Add(C("200", "Lama", "Nama Master Yang Sangat Panjang Sekali"));
            calon.Add(C("300", "Lama", "   "));
            calon.Add(C("400", "Lama", "Baru\tTab"));
            calon.Add(C("500", "Lama", "Baru"));
            calon.Add(C("500", "Lama", "Baru Dua"));
            calon.Add(C("600", "Lama", "Baru Enam"));
            calon.Add(C("", "Lama", "Baru"));
            HashSet<string> di = S("11992", "453", "100", "200", "300", "400", "500");
            HasilPilihUbahNama p = UbahNamaPilih.Susun(calon, di, null, 20);
            List<string> ids = new List<string>();
            foreach (BarisUbahNama b in p.Terpilih) { ids.Add(b.Id); }
            Cek(Gabung(ids) == "400,453,500,11992", "calon urut numerik: " + Gabung(ids));
            Cek(p.Terpilih[0].NamaBaru == "Baru Tab", "spasi dan tab dirapikan");
            string alasanSama = "", alasanPanjang = "", alasanKosong = "", alasanDobel = "", alasanTidakAda = "", alasanIdKosong = "";
            foreach (DilewatiUbahNama d in p.Dilewati)
            {
                if (d.Id == "100") { alasanSama = d.Alasan; }
                if (d.Id == "200") { alasanPanjang = d.Alasan; }
                if (d.Id == "300") { alasanKosong = d.Alasan; }
                if (d.Id == "500" && d.Alasan == UbahNamaPilih.AlasanDobel) { alasanDobel = d.Alasan; }
                if (d.Id == "600") { alasanTidakAda = d.Alasan; }
                if (d.Id == "") { alasanIdKosong = d.Alasan; }
            }
            Cek(alasanSama == UbahNamaPilih.AlasanSama, "nama sama (abaikan kapital, kurung, spasi) dilewati");
            Cek(alasanPanjang == UbahNamaPilih.AlasanPanjang, "nama lebih dari 24 huruf dilewati");
            Cek(alasanKosong == UbahNamaPilih.AlasanNamaKosong, "nama master kosong dilewati");
            Cek(alasanDobel == UbahNamaPilih.AlasanDobel, "ID dobel dilewati");
            Cek(alasanTidakAda == UbahNamaPilih.AlasanTidakAda, "ID tidak ada di mesin dilewati");
            Cek(alasanIdKosong == UbahNamaPilih.AlasanIdKosong, "ID kosong dilewati");
            bool lempar = false;
            try { UbahNamaPilih.Susun(calon, null, null, 20); } catch (ArgumentNullException) { lempar = true; }
            Cek(lempar, "daftar ID mesin null ditolak");
            lempar = false;
            try { UbahNamaPilih.Susun(calon, di, null, 0); } catch (ArgumentOutOfRangeException) { lempar = true; }
            Cek(lempar, "batas 0 ditolak");
            p = UbahNamaPilih.Susun(calon, di, null, 2);
            Cek(p.Terpilih.Count == 2 && p.Tersisa.Count == 2, "batas 2: dua terpilih, dua tersisa");
            p = UbahNamaPilih.Susun(calon, di, S("400", "453", "500"), 2);
            Cek(p.MelebihiBatas && p.Terpilih.Count == 0, "centang melebihi batas ditolak");
            p = UbahNamaPilih.Susun(calon, di, S("453", "100"), 5);
            Cek(p.Terpilih.Count == 1 && p.Terpilih[0].Id == "453", "centang pada ID yang dilewati tidak ikut");

            // ---- Periksa ----
            Cek(UbahNamaTulis.Periksa(L(B("1", new string('A', 25)))).Length > 0, "nama 25 huruf ditolak penulis");
            Cek(UbahNamaTulis.Periksa(L(B("1", "A"), B("1", "B"))).Length > 0, "ID dobel ditolak penulis");
            Cek(UbahNamaTulis.Periksa(L(B("1", ""))).Length > 0, "nama kosong ditolak penulis");
            Cek(UbahNamaTulis.Periksa(new List<BarisUbahNama>()).Length > 0, "daftar kosong ditolak penulis");
            Cek(UbahNamaTulis.Periksa(L(B("1", "A"))) == "", "satu ID sah lolos");

            // ---- Tulis dan verifikasi ----
            z = new FakeZk();
            z.Tambah("1", "LAMA SATU", "pw1", 3, "jari-satu");
            z.Tambah("2", "LAMA DUA", "", 0, "jari-dua");
            z.Tambah("3", "TIDAK DISENTUH", "pwx", 0, "jari-tiga");
            h = UbahNamaTulis.Ubah(z, L(B("1", "Baru Satu"), B("2", "Baru Dua")), true, null, out g);
            Cek(g == "" && h.Count == 2 && h[0].Ditulis && h[1].Ditulis, "dua nama diterima mesin");
            Cek(z.User["1"][0] == "Baru Satu" && z.User["2"][0] == "Baru Dua" && z.User["3"][0] == "TIDAK DISENTUH", "nama berubah, user lain utuh");
            Cek(z.User["1"][2] == "3" && z.User["1"][1] == "pw1" && z.User["1"][3] == "1", "privilege, password, aktif dipertahankan");
            string urut = Gabung(z.Panggilan);
            Cek(urut.IndexOf("Set:") > urut.IndexOf("Enable:False") && urut.EndsWith("Refresh,Enable:True"), "urutan: nonaktif, tulis, refresh, aktif: " + urut);
            Cek(!h[0].Terverifikasi, "belum terverifikasi sebelum sambungan baru");
            UbahNamaTulis.Verifikasi(z, h, null);
            Cek(h[0].Sukses && h[1].Sukses, "verifikasi sambungan baru: sukses");

            z = new FakeZk();
            z.Tambah("1", "LAMA", "pw1", 0, "jari-satu");
            h = UbahNamaTulis.Ubah(z, L(B("1", "Baru"), B("999", "Hantu")), true, null, out g);
            Cek(g.Length > 0 && h.Count == 0, "ID tidak ada di mesin: seluruh batch batal");
            Cek(Gabung(z.Panggilan).IndexOf("Set:") < 0 && Gabung(z.Panggilan).IndexOf("Enable") < 0, "batal sebelum menyentuh nama dan tanpa menonaktifkan mesin: " + Gabung(z.Panggilan));

            z = new FakeZk();
            z.Tambah("1", "A", "", 0, "j1"); z.Tambah("2", "B", "", 0, "j2"); z.Tambah("3", "C", "", 0, "j3");
            z.GagalSetId = "2";
            h = UbahNamaTulis.Ubah(z, L(B("1", "A1"), B("2", "B1"), B("3", "C1")), true, null, out g);
            Cek(h[0].Ditulis && !h[1].Ditulis && !h[2].Ditulis, "berhenti di galat pertama");
            Cek(z.User["3"][0] == "C" && z.User["2"][0] == "B", "ID setelah galat tidak disentuh");
            Cek(Gabung(z.Panggilan).EndsWith("Enable:True"), "mesin diaktifkan kembali setelah galat");

            z = new FakeZk();
            z.Tambah("1", "A", "", 0, "j1");
            z.LemparSetId = "1";
            h = UbahNamaTulis.Ubah(z, L(B("1", "A1")), true, null, out g);
            Cek(!h[0].Ditulis && Gabung(z.Panggilan).EndsWith("Enable:True"), "galat tak terduga: mesin tetap diaktifkan kembali");

            z = new FakeZk();
            z.Tambah("1", "A", "", 0, "j1");
            z.SetMerusakJari = true;
            h = UbahNamaTulis.Ubah(z, L(B("1", "A1")), false, null, out g);
            UbahNamaTulis.Verifikasi(z, h, null);
            Cek(h[0].Ditulis && !h[0].Terverifikasi && h[0].Pesan.IndexOf("JARI") >= 0, "jari hilang terdeteksi verifikasi: " + h[0].Pesan);
            Cek(Gabung(z.Panggilan).IndexOf("Enable") < 0, "tanpa centang nonaktifkan: tidak memanggil EnableDevice");

            z = new FakeZk();
            Cek(UbahNamaTulis.Ubah(null, L(B("1", "A")), true, null, out g).Count == 0 && g.Length > 0, "tanpa sambungan ditolak");
            h = UbahNamaTulis.Ubah(z, new List<BarisUbahNama>(), true, null, out g);
            Cek(g.Length > 0 && z.Panggilan.Count == 0, "daftar kosong: tidak ada panggilan ke mesin");

            // ---- Catatan tidak memuat password; sumber tidak memuat fungsi penghapus ----
            z = new FakeZk();
            z.Tambah("1", "A", "rahasia123", 0, "j1");
            List<string> log = new List<string>();
            h = UbahNamaTulis.Ubah(z, L(B("1", "A1")), true, delegate (string s) { log.Add(s); }, out g);
            UbahNamaTulis.Verifikasi(z, h, delegate (string s) { log.Add(s); });
            Cek(Gabung(log).IndexOf("rahasia123") < 0 && z.PwDiterima == "rahasia123", "password diteruskan apa adanya dan tidak masuk catatan");

            if (args.Length > 0 && File.Exists(args[0]))
            {
                string isi = File.ReadAllText(args[0]);
                string[] larang = new string[] { "SSR_DeleteEnrollData", "ClearData", "ClearAdminPrivilege", "ClearKeeperData", "DeleteEnrollData", "SetUserTmpExStr", "ClearGLog" };
                bool bersih = true;
                foreach (string s in larang) { if (isi.IndexOf(s, StringComparison.Ordinal) >= 0) { bersih = false; Console.WriteLine("       memuat: " + s); } }
                Cek(bersih, "kode sumber tidak memuat fungsi hapus, reset, atau tulis jari");
            }

            Console.WriteLine();
            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}