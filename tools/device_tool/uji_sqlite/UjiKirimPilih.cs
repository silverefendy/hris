using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

namespace UjiKirimPilih
{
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

        static CalonKirim C(string id, string nama)
        {
            CalonKirim c = new CalonKirim();
            c.Id = id;
            c.Nama = nama;
            return c;
        }

        static HashSet<string> S(params string[] x) { return new HashSet<string>(x); }

        static List<CalonKirim> Banyak(int mulai, int jumlah)
        {
            List<CalonKirim> l = new List<CalonKirim>();
            for (int i = 0; i < jumlah; i++) { l.Add(C((mulai + i).ToString(), "Orang " + (mulai + i))); }
            return l;
        }

        static int Main()
        {
            // K1 urutan numerik, data fiktif
            List<CalonKirim> a = new List<CalonKirim>();
            a.Add(C("12010", "Budi")); a.Add(C("999", "Uji")); a.Add(C("12001", "Sari"));
            HasilPilihKirim h = KirimMesinPilih.Susun(a, null, null, null, true, null, 20);
            Cek(h.Terpilih.Count == 3 && h.Terpilih[0].Id == "999" && h.Terpilih[1].Id == "12001" && h.Terpilih[2].Id == "12010", "K1 urut numerik, set null aman");

            // K2 sudah ada di mesin dilewati
            h = KirimMesinPilih.Susun(a, S("12001"), null, null, true, null, 20);
            Cek(h.Terpilih.Count == 2 && h.Dilewati.Count == 1 && h.Dilewati[0].Id == "12001" && h.Dilewati[0].Alasan == KirimMesinPilih.AlasanSudahAda, "K2 yang sudah ada dilewati");

            // K3 ID dobel
            List<CalonKirim> dobel = new List<CalonKirim>();
            dobel.Add(C("100", "A")); dobel.Add(C(" 100 ", "B"));
            h = KirimMesinPilih.Susun(dobel, null, null, null, true, null, 20);
            Cek(h.Terpilih.Count == 1 && h.Dilewati.Count == 1 && h.Dilewati[0].Alasan == KirimMesinPilih.AlasanDobel, "K3 ID dobel dilewati");

            // K4 batas 20 dari 25
            h = KirimMesinPilih.Susun(Banyak(20001, 25), null, null, null, true, null, 20);
            Cek(h.Terpilih.Count == 20 && h.Tersisa.Count == 5 && h.Terpilih[0].Id == "20001" && h.Tersisa[0].Id == "20021", "K4 batas 20, sisa 5");

            // K5 tanda jari
            List<CalonKirim> t = new List<CalonKirim>();
            t.Add(C("30001", "Siap")); t.Add(C("30002", "Tanpa")); t.Add(C("30003", "Konflik"));
            Dictionary<string, int> aman = new Dictionary<string, int>();
            aman["30001"] = 2; aman["30003"] = 1;
            Dictionary<string, int> konflik = new Dictionary<string, int>();
            konflik["30003"] = 1;
            h = KirimMesinPilih.Susun(t, null, aman, konflik, true, null, 20);
            Cek(h.Terpilih[0].Tanda == KirimMesinPilih.TandaSiap && h.Terpilih[1].Tanda == KirimMesinPilih.TandaTanpaJari && h.Terpilih[2].Tanda == KirimMesinPilih.TandaKonflik, "K5 tanda jari siap, tanpa jari, konflik");

            // K6 jari tidak disertakan
            h = KirimMesinPilih.Susun(t, null, aman, konflik, false, null, 20);
            Cek(h.Terpilih.Count == 3 && h.Terpilih[0].Tanda == KirimMesinPilih.TandaJariOff && h.Terpilih[2].Tanda == KirimMesinPilih.TandaJariOff, "K6 jari tidak disertakan");

            // K7 dicentang melebihi batas: tidak ada yang terpilih
            List<CalonKirim> dua5 = Banyak(20001, 25);
            HashSet<string> c21 = new HashSet<string>();
            for (int i = 0; i < 21; i++) { c21.Add((20001 + i).ToString()); }
            h = KirimMesinPilih.Susun(dua5, null, null, null, true, c21, 20);
            Cek(h.MelebihiBatas && h.Terpilih.Count == 0, "K7 centang melebihi batas ditolak");

            // K8 dicentang subset
            h = KirimMesinPilih.Susun(dua5, null, null, null, true, S("20003", "20001"), 20);
            Cek(!h.MelebihiBatas && h.Terpilih.Count == 2 && h.Terpilih[0].Id == "20001" && h.Terpilih[1].Id == "20003" && h.Tersisa.Count == 0, "K8 centang sebagian, urut");

            // K9 ID dan nama kosong
            List<CalonKirim> k = new List<CalonKirim>();
            k.Add(C("", "Tanpa ID")); k.Add(C("500", "")); k.Add(C("501", "Ada"));
            h = KirimMesinPilih.Susun(k, null, null, null, true, null, 20);
            Cek(h.Terpilih.Count == 1 && h.Terpilih[0].Id == "501" && h.Dilewati.Count == 2, "K9 ID kosong dan nama kosong dilewati");

            // K10 konfirmasi nama mesin
            Cek(KirimMesinPilih.CocokKonfirmasi("Mesin A ", " mesin a"), "K10a konfirmasi cocok (abaikan huruf besar dan spasi tepi)");
            Cek(!KirimMesinPilih.CocokKonfirmasi("Mesin B", "Mesin A"), "K10b konfirmasi beda ditolak");
            Cek(!KirimMesinPilih.CocokKonfirmasi("", "Mesin A") && !KirimMesinPilih.CocokKonfirmasi(null, null), "K10c konfirmasi kosong ditolak");

            // K11 batas tidak sah
            try { KirimMesinPilih.Susun(a, null, null, null, true, null, 0); Cek(false, "K11 batas 0 harus galat"); }
            catch (ArgumentOutOfRangeException) { Cek(true, "K11 batas 0 ditolak"); }

            // K12 ID yang dicentang tetapi tidak layak tidak ikut
            h = KirimMesinPilih.Susun(a, S("12001"), null, null, true, S("12001", "999"), 20);
            Cek(h.Terpilih.Count == 1 && h.Terpilih[0].Id == "999", "K12 centang pada ID yang sudah ada tidak ikut");

            Console.WriteLine();
            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}