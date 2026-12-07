using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using HrisDeviceTool.Data;

public static class UjiTemplateMaster
{
    static int gagal = 0;

    static void Cek(string kode, string uraian, bool ok, string info)
    {
        if (!ok) { gagal++; }
        Console.WriteLine((ok ? "OK     " : "GAGAL  ") + kode + " " + uraian + (info.Length > 0 ? "  |  " + info : ""));
    }

    static long Skalar(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { return Convert.ToInt64(cmd.ExecuteScalar()); }
    }

    static string Teks(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
        {
            object o = cmd.ExecuteScalar();
            return (o == null || o == DBNull.Value) ? "" : Convert.ToString(o);
        }
    }

    static void Jalan(SQLiteConnection c, string sql)
    {
        using (SQLiteCommand cmd = new SQLiteCommand(sql, c)) { cmd.ExecuteNonQuery(); }
    }

    static SQLiteConnection BuatDb(string berkas)
    {
        SQLiteConnection c = new SQLiteConnection("Data Source=" + berkas + ";Version=3;");
        c.Open();
        Jalan(c, "CREATE TABLE user_mesin (mesin TEXT NOT NULL, id_mesin TEXT NOT NULL, jumlah_jari INTEGER, PRIMARY KEY (mesin, id_mesin))");
        Jalan(c, "CREATE TABLE template_jari (mesin TEXT NOT NULL, id_mesin TEXT NOT NULL, jari INTEGER NOT NULL, flag INTEGER, versi INTEGER, panjang INTEGER, hash TEXT, data BLOB, diambil TEXT, PRIMARY KEY (mesin, id_mesin, jari))");
        Jalan(c, "CREATE TABLE user_master (id_mesin TEXT NOT NULL PRIMARY KEY, nama_mesin TEXT, privilege INTEGER, nomor_kartu TEXT, dokumen_hris TEXT, status TEXT NOT NULL DEFAULT 'draf', sumber TEXT, dibuat TEXT, diubah TEXT)");
        Jalan(c, "CREATE TABLE template_master (id_mesin TEXT NOT NULL, jari INTEGER NOT NULL, versi INTEGER, flag INTEGER, panjang INTEGER, hash TEXT, data BLOB, asal_mesin TEXT, diubah TEXT, PRIMARY KEY (id_mesin, jari))");
        Jalan(c, "CREATE TABLE master_log (id INTEGER PRIMARY KEY AUTOINCREMENT, waktu TEXT NOT NULL, pengguna TEXT, peran TEXT, id_mesin TEXT NOT NULL, kolom TEXT, nilai_lama TEXT, nilai_baru TEXT, catatan TEXT)");
        string[] master = new string[] { "12001|draf", "12002|draf", "12003|konflik", "12004|nonaktif", "12005|dikonfirmasi" };
        foreach (string m in master)
        {
            string[] p = m.Split('|');
            Jalan(c, "INSERT INTO user_master (id_mesin, nama_mesin, status) VALUES ('" + p[0] + "', 'FIKTIF " + p[0] + "', '" + p[1] + "')");
        }
        return c;
    }

    static BarisTemplate T(string id, int jari, string isi)
    {
        BarisTemplate b = new BarisTemplate();
        b.Id = id;
        b.Jari = jari;
        b.Flag = 1;
        b.Panjang = isi.Length;
        b.Isi = isi;
        return b;
    }

    static void Isi(SQLiteConnection c, string mesin, byte[] kunci, params BarisTemplate[] baris)
    {
        TemplateStore.Simpan(c, mesin, 10, new List<BarisTemplate>(baris), kunci);
    }

    static void IsiData(SQLiteConnection c, byte[] kunci)
    {
        Isi(c, "Sizing", kunci, T("12001", 3, "AAAA"), T("12001", 5, "BBBB"), T("12002", 1, "CCCC"), T("12003", 1, "EEEE"), T("12004", 1, "HHHH"), T("99901", 1, "GGGG"));
        Isi(c, "Finishing", kunci, T("12001", 3, "AAAA"), T("12002", 1, "DDDD"));
        Isi(c, "Kanan", kunci, T("12005", 2, "FFFF"));
        Jalan(c, "UPDATE template_jari SET diambil = '2026-12-01 10:00:00' WHERE mesin = 'Sizing'");
        Jalan(c, "UPDATE template_jari SET diambil = '2026-12-02 10:00:00' WHERE mesin = 'Finishing'");
    }

    public static int Main()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hdt_uji_tm_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try { Uji(folder); }
        catch (Exception e) { Console.WriteLine("GAGAL  galat tak terduga: " + e); gagal++; }
        finally { try { SQLiteConnection.ClearAllPools(); Directory.Delete(folder, true); } catch { } }
        Console.WriteLine();
        Console.WriteLine(gagal == 0 ? "SEMUA LULUS" : "ADA YANG GAGAL: " + gagal);
        return gagal == 0 ? 0 : 1;
    }

    static void Uji(string folder)
    {
        Console.WriteLine("Uji TemplateMaster (database sementara, data fiktif)");
        byte[] kunci = TemplateStore.KunciBaru();
        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "a.sqlite")))
        {
            IsiData(c, kunci);
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Cek("T1", "hitung: 9 baris, 1 tanpa master, 2 dilewati status, 3 jari siap, 1 beda, 3 ID layak",
                lap.BarisTemplate == 9 && lap.DilewatiTanpaMaster == 1 && lap.DilewatiStatus == 2
                && lap.Baris.Count == 3 && lap.DaftarBeda.Count == 1 && lap.IdLayak == 3 && lap.TidakBisaDibuka == 0,
                lap.BarisTemplate + "/" + lap.DilewatiTanpaMaster + "/" + lap.DilewatiStatus + "/" + lap.Baris.Count + "/" + lap.DaftarBeda.Count + "/" + lap.IdLayak);
            Cek("T1b", "jari beda adalah 12002 jari 1 dengan dua mesin",
                lap.DaftarBeda[0].Id == "12002" && lap.DaftarBeda[0].Jari == 1 && lap.DaftarBeda[0].Mesin.Count == 2, "");

            HasilTemplateMaster pr = TemplateMaster.Terapkan(c, lap, kunci, false);
            Cek("T2", "pratinjau: 3 ditambah, tidak menulis apa pun",
                pr.Ditambah == 3 && !pr.Ditulis && Skalar(c, "select count(*) from template_master") == 0 && Skalar(c, "select count(*) from master_log") == 0, "");

            HasilTemplateMaster tl = TemplateMaster.Terapkan(c, lap, kunci, true);
            Cek("T3", "tulis: 3 ditambah, 2 ID tercatat di master_log",
                tl.Ditambah == 3 && tl.Ditulis && tl.IdBerubah == 2
                && Skalar(c, "select count(*) from template_master") == 3 && Skalar(c, "select count(*) from master_log") == 2,
                Skalar(c, "select count(*) from template_master") + " baris, log " + Skalar(c, "select count(*) from master_log"));

            Cek("T4", "asal 12001 jari 3 = Finishing (paling baru ditarik)",
                Teks(c, "select asal_mesin from template_master where id_mesin='12001' and jari=3") == "Finishing", "");

            byte[] blob = null;
            using (SQLiteCommand q = new SQLiteCommand("select data from template_master where id_mesin='12001' and jari=3", c)) { blob = (byte[])q.ExecuteScalar(); }
            string isi;
            bool bukaMaster = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks(TemplateMaster.KonteksMaster, "12001", 3), out isi);
            Cek("T5", "baris master terbuka dengan konteks master dan isinya sama", bukaMaster && isi == "AAAA", "");
            string isi2;
            bool bukaMesin = TemplateStore.TryBuka(kunci, blob, TemplateStore.Konteks("Sizing", "12001", 3), out isi2);
            Cek("T6", "baris master TIDAK terbuka dengan konteks mesin (terikat ke master)", !bukaMesin, "");

            string hashAsli = Teks(c, "select hash from template_jari where mesin='Sizing' and id_mesin='12001' and jari=3");
            string hashMaster = Teks(c, "select hash from template_master where id_mesin='12001' and jari=3");
            Cek("T7", "hash master = hash template mesin", hashAsli.Length == 64 && hashAsli == hashMaster, "");

            Cek("T8", "template_jari tidak berubah (9 baris)", Skalar(c, "select count(*) from template_jari") == 9, "");

            LaporanTemplateMaster lap2 = TemplateMaster.Hitung(c, kunci);
            HasilTemplateMaster ulang = TemplateMaster.Terapkan(c, lap2, kunci, true);
            Cek("T9", "ulang: 0 ditambah, 3 tanpa perubahan, log tidak bertambah",
                ulang.Ditambah == 0 && ulang.TanpaPerubahan == 3 && Skalar(c, "select count(*) from master_log") == 2, "");

            Jalan(c, "UPDATE template_master SET hash = 'x' WHERE id_mesin='12005' AND jari=2");
            LaporanTemplateMaster lap3 = TemplateMaster.Hitung(c, kunci);
            HasilTemplateMaster dil = TemplateMaster.Terapkan(c, lap3, kunci, true);
            Cek("T10", "baris master yang berbeda tidak ditimpa (dilewati 1)",
                dil.Dilewati == 1 && dil.TanpaPerubahan == 2 && Teks(c, "select hash from template_master where id_mesin='12005' and jari=2") == "x", "");

            LaporanTemplateMaster salah = TemplateMaster.Hitung(c, TemplateStore.KunciBaru());
            Cek("T11", "kunci salah: 6 tidak bisa dibuka, 0 calon",
                salah.TidakBisaDibuka == 6 && salah.Baris.Count == 0 && salah.DaftarBeda.Count == 0, salah.TidakBisaDibuka + "/" + salah.Baris.Count);
        }

        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "b.sqlite")))
        {
            IsiData(c, kunci);
            Jalan(c, "CREATE TRIGGER gagal_uji BEFORE INSERT ON template_master WHEN NEW.jari = 5 BEGIN SELECT RAISE(ABORT, 'uji gagal'); END");
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            bool galat = false;
            try { TemplateMaster.Terapkan(c, lap, kunci, true); } catch (Exception) { galat = true; }
            Cek("T12", "gagal di tengah: semua dibatalkan (master dan log kosong)",
                galat && Skalar(c, "select count(*) from template_master") == 0 && Skalar(c, "select count(*) from master_log") == 0, "");
        }

        using (SQLiteConnection c = BuatDb(Path.Combine(folder, "c.sqlite")))
        {
            IsiData(c, kunci);
            Jalan(c, "UPDATE template_jari SET data = x'0102030405' WHERE mesin='Kanan' AND id_mesin='12005'");
            LaporanTemplateMaster lap = TemplateMaster.Hitung(c, kunci);
            Cek("T13", "data rusak satu baris: dilaporkan, yang lain tetap diproses",
                lap.TidakBisaDibuka == 1 && lap.Baris.Count == 2, lap.TidakBisaDibuka + "/" + lap.Baris.Count);
        }
    }
}