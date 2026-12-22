using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

static class UjiTindakan
{
    static int gagal = 0, total = 0;

    static void Cek(bool k, string nama)
    {
        total++;
        if (!k) { gagal++; }
        Console.WriteLine((k ? "OK     " : "GAGAL  ") + nama);
    }

    static void Sql(SQLiteConnection c, string s)
    {
        using (SQLiteCommand q = new SQLiteCommand(s, c)) { q.ExecuteNonQuery(); }
    }

    static SnapRow Snap(string id)
    {
        SnapRow s = new SnapRow();
        s.Mesin = "Kiri"; s.Id = id; s.Nama = "X"; s.Diambil = "2026-12-22 10:00:00";
        return s;
    }

    static int Main()
    {
        string f = Path.Combine(Path.GetTempPath(), "uji_tindakan_" + Guid.NewGuid().ToString("N") + ".sqlite");
        using (SQLiteConnection c = HdtDatabase.Buka(f))
        {
            using (SQLiteCommand q = new SQLiteCommand("PRAGMA user_version", c)) { Cek(Convert.ToInt32(q.ExecuteScalar()) == 13, "T1 skema 13"); }
            Sql(c, "INSERT INTO mesin (nama) VALUES ('Kiri')");
            Sql(c, "INSERT INTO department_hris (nama) VALUES ('Wood')");
            Sql(c, "INSERT INTO user_master (id_mesin, nama_mesin, status, department) VALUES ('1','A','draf','Wood')");
            Sql(c, "INSERT INTO user_master (id_mesin, nama_mesin, status, department) VALUES ('2','B','nonaktif','Wood')");

            Cek(PenempatanDb.Tambah(c, "department", "Wood", "Kiri", true, "uji", "uji") == "" && PenempatanDb.Daftar(c)[0].Tindakan == "kirim", "T2 bawaan kirim");
            Cek(PenempatanDb.Tambah(c, "department", "Wood", "Kiri", true, "uji", "uji", "hapus") == "", "T3 aturan hapus boleh ditambah");

            PenempatanHasil h = PenempatanDb.Hitung(c);
            Cek(h.Konflik.Contains("1\u0001kiri") && !h.PerId.ContainsKey("1") && !h.PerIdHapus.ContainsKey("1"), "T4 konflik tidak diproses");
            Cek(h.PerIdHapus.ContainsKey("2") && !h.PerId.ContainsKey("2"), "T5 nonaktif hanya masuk hapus");

            List<SnapRow> snap = new List<SnapRow>();
            snap.Add(Snap("1")); snap.Add(Snap("2"));
            RencanaMesin r = PenempatanRencana.Hitung(h.PerId, PenempatanDb.NamaSemuaId(c), snap, new List<string>(new string[] { "Kiri" }), DateTime.Now, h.PerIdHapus, h.Konflik)[0];
            Cek(r.Konflik == 1 && r.Dihapus == 1 && r.Ditambah == 0, "T6 kategori rencana");

            long idKirim = PenempatanDb.Daftar(c)[0].Id;
            Cek(PenempatanDb.SetTindakan(c, idKirim, "hapus", "uji", "uji") != "", "T7 ganti jadi aturan kembar ditolak");
            PenempatanDb.SetAktif(c, idKirim, false, "uji", "uji");
            h = PenempatanDb.Hitung(c);
            Cek(h.PerIdHapus.Count == 2 && h.PerId.Count == 0 && h.Konflik.Count == 0, "T8 kirim nonaktif: keduanya hapus");
            Cek(PenempatanDb.Tambah(c, "orang", "1", "Kiri", true, "uji", "uji", "buang") != "", "T9 tindakan salah ditolak");
        }
        Console.WriteLine("Total " + total + ", GAGAL " + gagal);
        return gagal == 0 ? 0 : 1;
    }
}