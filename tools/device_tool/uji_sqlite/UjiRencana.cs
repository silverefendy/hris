using System;
using System.Collections.Generic;
using HrisDeviceTool.Data;

public static class UjiRencana
{
    static int gagal = 0;

    static void Cek(string kode, string uraian, bool ok, string info)
    {
        if (!ok) { gagal++; }
        Console.WriteLine((ok ? "OK     " : "GAGAL  ") + kode + " " + uraian + (info.Length > 0 ? "  |  " + info : ""));
    }

    static SnapRow S(string mesin, string id, string nama, string diambil)
    {
        SnapRow s = new SnapRow();
        s.Mesin = mesin;
        s.Id = id;
        s.Nama = nama;
        s.Diambil = diambil;
        return s;
    }

    static List<string> L(params string[] x)
    {
        return new List<string>(x);
    }

    static RencanaMesin Cari(List<RencanaMesin> l, string nama)
    {
        foreach (RencanaMesin m in l) { if (m.Mesin == nama) { return m; } }
        return null;
    }

    static RencanaBaris Baris(RencanaMesin m, string id)
    {
        foreach (RencanaBaris b in m.Baris) { if (b.Id == id) { return b; } }
        return null;
    }

    public static int Main()
    {
        Console.WriteLine("Uji PenempatanRencana (data fiktif, tanpa database)");
        DateTime kini = new DateTime(2026, 12, 8, 12, 0, 0);

        Dictionary<string, List<string>> perId = new Dictionary<string, List<string>>();
        perId["1"] = L("Alfa", "Beta");
        perId["2"] = L("Alfa");
        perId["3"] = L("Beta");
        Dictionary<string, string> master = new Dictionary<string, string>();
        master["1"] = "Budi Santoso";
        master["2"] = "Sari";
        master["3"] = "Joko";
        master["4"] = "Dewi";
        List<SnapRow> snap = new List<SnapRow>();
        snap.Add(S("alfa", "1", "BUDI SANTOSO", "2026-12-07 10:00:00"));
        snap.Add(S("alfa", "2", "Sari (Marketing)", "2026-12-07 10:00:00"));
        snap.Add(S("alfa", "4", "Dewi", "2026-12-07 10:00:00"));
        snap.Add(S("alfa", "9", "Tamu", "2026-12-07 10:00:00"));
        snap.Add(S("Beta", "1", "Budi", "2026-11-20 10:00:00"));
        List<string> daftar = L("Gamma", "Beta", "Alfa");

        Cek("R1", "Rapikan: kurung dibuang, spasi dirapikan, null aman",
            PenempatanRencana.Rapikan("LINDA (Marketing CML)") == "linda" && PenempatanRencana.Rapikan("  A   B ") == "a b" && PenempatanRencana.Rapikan(null) == "", "");

        List<RencanaMesin> h = PenempatanRencana.Hitung(perId, master, snap, daftar, kini);
        Cek("R2", "tiga mesin, urut Alfa, Beta, Gamma", h.Count == 3 && h[0].Mesin == "Alfa" && h[1].Mesin == "Beta" && h[2].Mesin == "Gamma", "");

        RencanaMesin a = Cari(h, "Alfa");
        Cek("R3", "Alfa: snapshot ada (huruf nama mesin beda), 4 ID, umur 1 hari, tidak usang",
            a.AdaSnapshot && a.DiMesin == 4 && a.UmurHari == 1 && !a.Usang, "umur " + a.UmurHari);
        Cek("R4", "Alfa: sesuai 2, di luar aturan 1, tak dikenal 1, ditambah 0, nama beda 0",
            a.Sesuai == 2 && a.DiLuarAturan == 1 && a.TidakDikenal == 1 && a.Ditambah == 0 && a.NamaBeda == 0,
            a.Sesuai + "/" + a.DiLuarAturan + "/" + a.TidakDikenal + "/" + a.Ditambah + "/" + a.NamaBeda);
        RencanaBaris b2 = Baris(a, "2");
        Cek("R5", "Alfa: ID 2 dengan nama berkurung dianggap sesuai", b2 != null && b2.Kategori == PenempatanRencana.KatSesuai, "");

        RencanaMesin b = Cari(h, "Beta");
        Cek("R6", "Beta: nama beda 1, ditambah 1, sesuai 0, usang, umur 18",
            b.NamaBeda == 1 && b.Ditambah == 1 && b.Sesuai == 0 && b.Usang && b.UmurHari == 18, "umur " + b.UmurHari);
        Cek("R7", "Beta: jumlah baris 2", b.Baris.Count == 2, b.Baris.Count.ToString());
        RencanaBaris b3 = Baris(b, "3");
        Cek("R8", "Beta: ID 3 perlu ditambah, nama master Joko, nama mesin kosong",
            b3 != null && b3.Kategori == PenempatanRencana.KatTambah && b3.NamaMaster == "Joko" && b3.NamaMesin == "", "");

        RencanaMesin g = Cari(h, "Gamma");
        Cek("R9", "Gamma: tanpa snapshot, tanpa baris", !g.AdaSnapshot && g.Baris.Count == 0, "");

        List<RencanaMesin> kosong = PenempatanRencana.Hitung(perId, master, new List<SnapRow>(), daftar, kini);
        bool semuaTanpa = true;
        foreach (RencanaMesin m in kosong) { if (m.AdaSnapshot || m.Baris.Count != 0) { semuaTanpa = false; } }
        Cek("R10", "snapshot kosong: tidak ada yang ditandai perlu ditambah", kosong.Count == 3 && semuaTanpa, "");

        List<SnapRow> rusak = new List<SnapRow>();
        rusak.Add(S("Alfa", "1", "Budi Santoso", "rusak"));
        List<RencanaMesin> hr = PenempatanRencana.Hitung(perId, master, rusak, daftar, kini);
        RencanaMesin ar = Cari(hr, "Alfa");
        Cek("R11", "waktu snapshot tidak terbaca: ditandai usang, tidak galat", ar.AdaSnapshot && ar.Usang && ar.UmurHari == -1, "");

        Console.WriteLine();
        Console.WriteLine(gagal == 0 ? "SEMUA LULUS" : "ADA YANG GAGAL: " + gagal);
        return gagal == 0 ? 0 : 1;
    }
}