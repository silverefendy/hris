using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

namespace UjiHapusKelompok
{
    static class Program
    {
        static int gagal = 0;
        static int total = 0;

        static void Cek(bool k, string nama)
        {
            total++;
            if (!k) { gagal++; }
            Console.WriteLine((k ? "OK     " : "GAGAL  ") + nama);
        }

        static int Main()
        {
            DataKelompok d = new DataKelompok();
            d.DeptId["1"] = "20.01"; d.DeptId["2"] = "20.02"; d.DeptId["3"] = "30.00";
            d.Induk["20.01"] = "20.00"; d.Induk["20.02"] = "20.00";
            string[] mesin = new string[] { "1", "2", "3", "4" };

            HashSet<string> h = HapusMesinKelompok.Pilih(1, "20.00", mesin, d);
            Cek(h.Count == 2 && h.Contains("1") && h.Contains("2"), "K1 induk mencakup sub");
            h = HapusMesinKelompok.Pilih(1, "20.02", mesin, d);
            Cek(h.Count == 1 && h.Contains("2"), "K2 satu sub saja");
            Cek(HapusMesinKelompok.Pilih(1, "", mesin, d).Count == 0, "K3 department kosong tidak memilih");
            Cek(HapusMesinKelompok.Pilih(0, "20.00", mesin, d).Count == 0, "K4 manual tidak memilih");
            Cek(HapusMesinKelompok.Pilih(3, "", mesin, d).Count == 0, "K5 pembagian kosong: luar tidak memilih");

            d.Pembagian.Add("1"); d.Pembagian.Add("99");
            h = HapusMesinKelompok.Pilih(2, "", mesin, d);
            Cek(h.Count == 1 && h.Contains("1"), "K6 masuk pembagian, hanya yang ada di mesin");
            h = HapusMesinKelompok.Pilih(3, "", mesin, d);
            Cek(h.Count == 3 && !h.Contains("1"), "K7 di luar pembagian");

            d.Induk["20.00"] = "20.01";
            Cek(HapusMesinKelompok.Pilih(1, "30.00", mesin, d).Count == 1, "K8 siklus tidak menggantung");
            Cek(HapusMesinKelompok.DaftarDepartment(mesin, d)["20.00"] == 2, "K9 hitungan department");

            CalonHapus a = new CalonHapus();
            a.Id = "1"; a.AdaCadangan = true; a.Admin = true;
            List<CalonHapus> l = new List<CalonHapus>();
            l.Add(a);
            HasilPilihHapus p = HapusMesinPilih.Susun(l, new HashSet<string>(mesin), false, true, new HashSet<string>(mesin), 100);
            Cek(p.Terpilih.Count == 0 && p.Dilewati.Count == 1 && p.Dilewati[0].Alasan == HapusMesinPilih.AlasanAdmin, "K10 admin tidak bisa dihapus walau dicentang");

            d.DaftarHapus.Add("2"); d.DaftarHapus.Add("88");
            h = HapusMesinKelompok.Pilih(4, "", mesin, d);
            Cek(h.Count == 1 && h.Contains("2"), "K11 daftar hapus, hanya yang ada di mesin");

            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}