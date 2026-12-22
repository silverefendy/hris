using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

namespace UjiHapusPilih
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

        static CalonHapus C(string id, string nama, bool cadangan)
        {
            CalonHapus c = new CalonHapus();
            c.Id = id;
            c.Nama = nama;
            c.AdaCadangan = cadangan;
            return c;
        }

        static HashSet<string> S(params string[] x) { return new HashSet<string>(x); }

        static List<CalonHapus> Banyak(int mulai, int jumlah)
        {
            List<CalonHapus> l = new List<CalonHapus>();
            for (int i = 0; i < jumlah; i++) { l.Add(C((mulai + i).ToString(), "Orang " + (mulai + i), true)); }
            return l;
        }

        static HashSet<string> Semua(List<CalonHapus> l)
        {
            HashSet<string> s = new HashSet<string>();
            foreach (CalonHapus c in l) { s.Add(c.Id.Trim()); }
            return s;
        }

        static int Main()
        {
            // H1 daftar ID di mesin wajib
            try { HapusMesinPilih.Susun(Banyak(100, 3), null, false, false, null, 50); Cek(false, "H1 idDiMesin null harus galat"); }
            catch (ArgumentNullException) { Cek(true, "H1 idDiMesin null ditolak"); }

            // H2 hanya ID uji 999xx
            List<CalonHapus> u = new List<CalonHapus>();
            u.Add(C("99901", "Uji A", true)); u.Add(C("12001", "Asli", true)); u.Add(C("99999", "Uji B", true));
            u.Add(C("999", "Pendek", true)); u.Add(C("9990", "Empat", true)); u.Add(C("999012", "Enam", true));
            HasilPilihHapus h = HapusMesinPilih.Susun(u, Semua(u), true, false, null, 50);
            Cek(h.Terpilih.Count == 2 && h.Terpilih[0].Id == "99901" && h.Terpilih[1].Id == "99999", "H2 tahap awal: hanya 99901 dan 99999 terpilih");
            Cek(h.Dilewati.Count == 4 && h.Dilewati[0].Alasan == HapusMesinPilih.AlasanBukanIdUji, "H2b empat lainnya dilewati: bukan ID uji");

            // H3 batasan ID uji dimatikan: semua layak
            h = HapusMesinPilih.Susun(u, Semua(u), false, false, null, 50);
            Cek(h.Terpilih.Count == 6, "H3 tanpa batasan ID uji, semua enam terpilih");

            // H4 yang tidak ada di mesin dilewati
            List<CalonHapus> a = new List<CalonHapus>();
            a.Add(C("99901", "Ada", true)); a.Add(C("99902", "Tidak ada", true));
            h = HapusMesinPilih.Susun(a, S("99901"), true, false, null, 50);
            Cek(h.Terpilih.Count == 1 && h.Terpilih[0].Id == "99901" && h.Dilewati.Count == 1 && h.Dilewati[0].Alasan == HapusMesinPilih.AlasanTidakAda, "H4 ID yang tidak ada di mesin dilewati");

            // H5 ID dobel dan ID kosong
            List<CalonHapus> d = new List<CalonHapus>();
            d.Add(C("99901", "A", true)); d.Add(C(" 99901 ", "B", true)); d.Add(C("", "Kosong", true));
            h = HapusMesinPilih.Susun(d, S("99901"), true, false, null, 50);
            Cek(h.Terpilih.Count == 1 && h.Dilewati.Count == 2 && h.Dilewati[0].Alasan == HapusMesinPilih.AlasanDobel && h.Dilewati[1].Alasan == HapusMesinPilih.AlasanIdKosong, "H5 dobel dan ID kosong dilewati");

            // H6 tanpa cadangan: dilewati bila tidak diizinkan, terpilih bila diizinkan
            List<CalonHapus> t = new List<CalonHapus>();
            t.Add(C("99901", "Ada cadangan", true)); t.Add(C("99902", "Tanpa cadangan", false));
            h = HapusMesinPilih.Susun(t, Semua(t), true, false, null, 50);
            Cek(h.Terpilih.Count == 1 && h.Terpilih[0].Tanda == HapusMesinPilih.TandaSiap && h.Dilewati.Count == 1 && h.Dilewati[0].Alasan == HapusMesinPilih.AlasanTanpaCadangan, "H6 tanpa cadangan dilewati");
            h = HapusMesinPilih.Susun(t, Semua(t), true, true, null, 50);
            Cek(h.Terpilih.Count == 2 && h.Terpilih[1].Tanda == HapusMesinPilih.TandaTanpaCadangan && h.Dilewati.Count == 0, "H6b izin tanpa cadangan: terpilih dengan tanda peringatan");

            // H7 batas 50 dari 60, urut numerik
            List<CalonHapus> banyak = Banyak(20001, 60);
            h = HapusMesinPilih.Susun(banyak, Semua(banyak), false, false, null, 50);
            Cek(h.Terpilih.Count == 50 && h.Tersisa.Count == 10 && h.Terpilih[0].Id == "20001" && h.Tersisa[0].Id == "20051", "H7 batas 50 dari 60, sisa 10");

            // H8 batas bisa diatur kecil
            h = HapusMesinPilih.Susun(banyak, Semua(banyak), false, false, null, 5);
            Cek(h.Terpilih.Count == 5 && h.Tersisa.Count == 55 && h.Batas == 5, "H8 batas 5 dari 60");

            // H9 dicentang melebihi batas: tidak ada yang terpilih
            HashSet<string> c6 = new HashSet<string>();
            for (int i = 0; i < 6; i++) { c6.Add((20001 + i).ToString()); }
            h = HapusMesinPilih.Susun(banyak, Semua(banyak), false, false, c6, 5);
            Cek(h.MelebihiBatas && h.Terpilih.Count == 0, "H9 centang melebihi batas ditolak");

            // H10 dicentang sebagian, hasil urut
            h = HapusMesinPilih.Susun(banyak, Semua(banyak), false, false, S("20003", "20001"), 50);
            Cek(!h.MelebihiBatas && h.Terpilih.Count == 2 && h.Terpilih[0].Id == "20001" && h.Terpilih[1].Id == "20003", "H10 centang sebagian, urut");

            // H11 yang dicentang tetapi tidak layak tidak ikut dihapus
            List<CalonHapus> m = new List<CalonHapus>();
            m.Add(C("99901", "Uji", true)); m.Add(C("12001", "Asli", true));
            h = HapusMesinPilih.Susun(m, Semua(m), true, false, S("99901", "12001"), 50);
            Cek(h.Terpilih.Count == 1 && h.Terpilih[0].Id == "99901", "H11 ID asli yang dicentang tidak ikut pada tahap awal");

            // H12 batas tidak sah
            try { HapusMesinPilih.Susun(m, Semua(m), true, false, null, 0); Cek(false, "H12 batas 0 harus galat"); }
            catch (ArgumentOutOfRangeException) { Cek(true, "H12 batas 0 ditolak"); }
            try { HapusMesinPilih.Susun(m, Semua(m), true, false, null, HapusMesinPilih.BatasMaks + 1); Cek(false, "H12b batas di atas maksimum harus galat"); }
            catch (ArgumentOutOfRangeException) { Cek(true, "H12b batas di atas maksimum ditolak"); }

            // H13 konfirmasi nama mesin
            Cek(HapusMesinPilih.CocokKonfirmasi("Cemara ", " cemara"), "H13a konfirmasi cocok");
            Cek(!HapusMesinPilih.CocokKonfirmasi("Kiri", "Cemara"), "H13b konfirmasi beda ditolak");
            Cek(!HapusMesinPilih.CocokKonfirmasi("", "Cemara") && !HapusMesinPilih.CocokKonfirmasi(null, null), "H13c konfirmasi kosong ditolak");

            // H14 definisi ID uji
            Cek(HapusMesinPilih.IdUji("99900") && HapusMesinPilih.IdUji("99999") && HapusMesinPilih.IdUji(" 99901 "), "H14a 99900, 99999, dan 99901 berspasi adalah ID uji");
            Cek(!HapusMesinPilih.IdUji("99800") && !HapusMesinPilih.IdUji("99901a") && !HapusMesinPilih.IdUji("") && !HapusMesinPilih.IdUji(null), "H14b 99800, 99901a, kosong, null bukan ID uji");
            Cek(!HapusMesinPilih.IdUji("\uFF19\uFF19\uFF19\uFF10\uFF11"), "H14c angka lebar penuh bukan ID uji");
            Cek(!HapusMesinPilih.TahapAwalHanyaIdUji && HapusMesinPilih.BatasBawaan == 5, "H14d kunci ID uji dibuka, batas bawaan 5");

            // H15 daftar calon kosong atau null
            h = HapusMesinPilih.Susun(null, S("99901"), true, false, null, 50);
            Cek(h.Terpilih.Count == 0 && h.Dilewati.Count == 0 && !h.MelebihiBatas, "H15 calon null aman");

            Console.WriteLine();
            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}
