using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiKaryawanHris
{
    static int lulus, gagal;

    static void Cek(string nama, bool ok)
    {
        if (ok) { lulus++; Console.WriteLine("  OK    " + nama); }
        else { gagal++; Console.WriteLine("  GAGAL " + nama); }
    }

    static long Skalar(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
    }

    static bool AdaKolom(SQLiteConnection c, string tabel, string kolom)
    {
        using (SQLiteCommand cmd = new SQLiteCommand("PRAGMA table_info(" + tabel + ")", c))
        using (SQLiteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                if (string.Equals(Convert.ToString(r["name"]), kolom, StringComparison.OrdinalIgnoreCase)) { return true; }
            }
        }
        return false;
    }

    const string K1 = "{\"message\":{\"kolom\":[\"dokumen\",\"id_finger\",\"no_induk\",\"nama\",\"jabatan\",\"department\",\"grup\"],\"baris\":[[\"HRE-1\",\"1\",\"\",\"Budi\",\"Staf\",\"Dept A\",\"Grup X\"],[\"HRE-2\",\"2\",\"B-2\",\"Sari\",\"\",\"\",\"\"],[\"HRE-3\",\"3\",\"\",\"Dewi\",\"\",\"Dept A\",\"\"]],\"peringatan\":[]}}";
    const string D1 = "{\"message\":{\"kolom\":[\"kode\",\"nama\",\"company\",\"induk\",\"is_group\",\"is_active\"],\"baris\":[[\"Dept A\",\"A\",\"CML\",\"\",0,1],[\"Dept B\",\"B\",\"CML\",\"Dept A\",1,1]],\"peringatan\":[]}}";

    public static int Main()
    {
        Console.WriteLine("Membaca balasan server");
        SalinanHris h = new SalinanHris();
        KaryawanDb.BacaKaryawan(K1, h);
        KaryawanDb.BacaDepartment(D1, h);
        Cek("Q1 tiga karyawan terbaca", h.Karyawan.Count == 3);
        Cek("Q2 isi baris pertama benar", h.Karyawan[0].Dokumen == "HRE-1" && h.Karyawan[0].IdFinger == "1"
            && h.Karyawan[0].Jabatan == "Staf" && h.Karyawan[0].Department == "Dept A" && h.Karyawan[0].Grup == "Grup X");
        Cek("Q3 dua department, is_group dan induk terbaca", h.Department.Count == 2 && h.Department[1].IsGroup == 1 && h.Department[1].Induk == "Dept A");
        bool ganda = false;
        try { KaryawanDb.BacaKaryawan(K1.Replace("HRE-2", "HRE-1"), new SalinanHris()); } catch (FormatException) { ganda = true; }
        Cek("Q4 dokumen ganda ditolak", ganda);
        bool hilang = false;
        try { KaryawanDb.BacaKaryawan(K1.Replace("\"grup\"", "\"lain\""), new SalinanHris()); } catch (FormatException) { hilang = true; }
        Cek("Q5 kolom hilang ditolak", hilang);

        Console.WriteLine("Database lokal");
        string berkas = Path.Combine(Path.GetTempPath(), "uji_kar_" + Guid.NewGuid().ToString("N") + ".sqlite");
        try
        {
            using (SQLiteConnection c = HdtDatabase.Buka(berkas))
            {
                Cek("Q6 skema v6 atau lebih baru", Skalar(c, "PRAGMA user_version") >= 6);
                Cek("Q7 kolom baru ada", AdaKolom(c, "karyawan_hris", "jabatan") && AdaKolom(c, "karyawan_hris", "grup")
                    && AdaKolom(c, "department_hris", "nama_tampil") && AdaKolom(c, "department_hris", "company") && AdaKolom(c, "department_hris", "is_group"));
                KaryawanDb.Simpan(c, h, new DateTime(2026, 11, 30, 10, 0, 0));
                Cek("Q8 simpan: 3 karyawan, 2 department, 1 catatan",
                    Skalar(c, "select count(*) from karyawan_hris") == 3 && Skalar(c, "select count(*) from department_hris") == 2
                    && Skalar(c, "select count(*) from salin_karyawan") == 1);

                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO user_mesin (mesin, id_mesin, nama, privilege, aktif) VALUES ('M1','1','Budi',0,1), ('M1','2','Sari',0,1)", c))
                { cmd.ExecuteNonQuery(); }
                List<Karyawan> daftar = DaftarKaryawan.Muat(c);
                string d1 = "?", d2 = "?";
                foreach (Karyawan k in daftar)
                {
                    if (k.Id == "1") { d1 = k.Departemen; }
                    if (k.Id == "2") { d2 = k.Departemen; }
                }
                Cek("Q9 tab Karyawan memakai department salinan (ID 1 = Dept A, ID 2 kosong)", d1 == "Dept A" && d2 == "");

                SalinanHris h2 = new SalinanHris();
                KaryawanHrisBaris b = new KaryawanHrisBaris();
                b.Dokumen = "HRE-9";
                b.IdFinger = "9";
                h2.Karyawan.Add(b);
                DepartmentHrisBaris dd = new DepartmentHrisBaris();
                dd.Kode = "Dept Z";
                h2.Department.Add(dd);
                KaryawanDb.Simpan(c, h2, new DateTime(2026, 11, 30, 11, 0, 0));
                Cek("Q10 salin ulang mengganti, bukan menambah (1 dan 1, catatan 2)",
                    Skalar(c, "select count(*) from karyawan_hris") == 1 && Skalar(c, "select count(*) from department_hris") == 1
                    && Skalar(c, "select count(*) from salin_karyawan") == 2);

                bool kosong = false;
                try { KaryawanDb.Simpan(c, new SalinanHris(), DateTime.Now); } catch (InvalidOperationException) { kosong = true; }
                Cek("Q11 salinan kosong ditolak dan data lama utuh", kosong && Skalar(c, "select count(*) from karyawan_hris") == 1);
            }
        }
        finally
        {
            SQLiteConnection.ClearAllPools();
            try { File.Delete(berkas); } catch (Exception) { }
        }
        Console.WriteLine("");
        Console.WriteLine("Hasil: " + lulus + " lulus, " + gagal + " gagal");
        return gagal == 0 ? 0 : 1;
    }
}