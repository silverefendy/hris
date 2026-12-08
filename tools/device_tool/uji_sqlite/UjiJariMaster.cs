using System;
using System.Collections.Generic;
using System.Data.SQLite;
using HrisDeviceTool.Data;

namespace UjiJariMaster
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

        static void Sisip(SQLiteConnection c, byte[] kunci, string id, int jari, int flag, string isi, string idKonteks, string hash)
        {
            byte[] blob = TemplateStore.Segel(kunci, isi, TemplateStore.Konteks(TemplateMaster.KonteksMaster, idKonteks, jari));
            using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO template_master (id_mesin, jari, versi, flag, panjang, hash, data, asal_mesin, diubah) VALUES (@id, @j, 10, @f, @p, @h, @d, 'uji', '2026-12-08')", c))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@j", jari);
                cmd.Parameters.AddWithValue("@f", flag);
                cmd.Parameters.AddWithValue("@p", isi.Length);
                cmd.Parameters.AddWithValue("@h", hash);
                cmd.Parameters.AddWithValue("@d", blob);
                cmd.ExecuteNonQuery();
            }
        }

        static SQLiteConnection Baru()
        {
            SQLiteConnection c = new SQLiteConnection("Data Source=:memory:");
            c.Open();
            using (SQLiteCommand cmd = new SQLiteCommand("CREATE TABLE template_master (id_mesin TEXT NOT NULL, jari INTEGER NOT NULL, versi INTEGER, flag INTEGER, panjang INTEGER, hash TEXT, data BLOB, asal_mesin TEXT, diubah TEXT, PRIMARY KEY (id_mesin, jari))", c))
            { cmd.ExecuteNonQuery(); }
            return c;
        }

        static int Main()
        {
            byte[] kunci = TemplateStore.KunciBaru();

            // U1 baca normal
            using (SQLiteConnection c = Baru())
            {
                Sisip(c, kunci, "99901", 5, 1, "TPL-A", "99901", TemplateMaster.Sha("TPL-A"));
                Sisip(c, kunci, "99901", 6, 1, "TPL-B", "99901", TemplateMaster.Sha("TPL-B"));
                Sisip(c, kunci, "99902", 5, 3, "TPL-C", "99902", TemplateMaster.Sha("TPL-C"));
                HasilBacaJari h = KirimJariMaster.Baca(c, kunci, new string[] { "99901", "99902", "99903" });
                Cek(h.PerId.Count == 2 && h.PerId["99901"].Count == 2 && h.JariDibaca == 3, "U1 jari terbuka untuk dua ID");
                Cek(h.PerId["99901"][0].Isi == "TPL-A" && h.PerId["99901"][1].Jari == 6 && h.PerId["99902"][0].Flag == 3, "U1b isi, nomor jari, dan flag benar");
                Cek(h.IdTanpaJari.Count == 1 && h.IdTanpaJari[0] == "99903", "U1c ID tanpa jari tercatat");
                Cek(h.JariGagalBuka == 0 && h.JariHashBeda == 0, "U1d tidak ada gagal buka atau hash beda");

                // U2 kunci salah
                byte[] kunciLain = TemplateStore.KunciBaru();
                HasilBacaJari h2 = KirimJariMaster.Baca(c, kunciLain, new string[] { "99901", "99902" });
                Cek(h2.JariGagalBuka == 3 && h2.PerId.Count == 0, "U2 kunci salah: semua gagal dibuka, tidak ada yang lolos");

                // U6 ID dobel dan kosong
                HasilBacaJari h6 = KirimJariMaster.Baca(c, kunci, new string[] { "99901", " 99901 ", "", null });
                Cek(h6.PerId.Count == 1 && h6.PerId["99901"].Count == 2, "U6 ID dobel dan kosong diabaikan");

                // U5 kunci kosong
                try { KirimJariMaster.Baca(c, null, new string[] { "99901" }); Cek(false, "U5 kunci null harus galat"); }
                catch (InvalidOperationException) { Cek(true, "U5 kunci null ditolak"); }
            }

            // U3 blob dipindah ke ID lain (konteks beda) harus ditolak
            using (SQLiteConnection c = Baru())
            {
                Sisip(c, kunci, "99904", 5, 1, "TPL-X", "99901", TemplateMaster.Sha("TPL-X"));
                HasilBacaJari h3 = KirimJariMaster.Baca(c, kunci, new string[] { "99904" });
                Cek(h3.JariGagalBuka == 1 && h3.PerId.Count == 0, "U3 blob dari ID lain ditolak (konteks segel)");
            }

            // U4 hash beda hanya peringatan
            using (SQLiteConnection c = Baru())
            {
                Sisip(c, kunci, "99905", 5, 1, "TPL-Y", "99905", "hash-salah");
                HasilBacaJari h4 = KirimJariMaster.Baca(c, kunci, new string[] { "99905" });
                Cek(h4.JariHashBeda == 1 && h4.PerId.Count == 1 && h4.PerId["99905"][0].Isi == "TPL-Y", "U4 hash beda: peringatan saja, jari tetap terbaca");
            }

            Console.WriteLine();
            Console.WriteLine("Total " + total + ", GAGAL " + gagal);
            return gagal == 0 ? 0 : 1;
        }
    }
}