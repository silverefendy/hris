using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace HrisDeviceTool.Data
{
    public class HasilTulisMaster
    {
        public int Calon;
        public int Ditambah;
        public int Diperbarui;
        public int TanpaPerubahan;
        public int Dilewati;
        public int Draf;
        public int Konflik;
        public bool Ditulis;
    }

    // Menerapkan hasil MasterUser.Hitung ke tabel user_master.
    // tulis = false: hanya menghitung (pratinjau), tidak menulis apa pun.
    public static class MasterTulis
    {
        public const string Sumber = "mesin";

        static string Teks(object o)
        {
            if (o == null || o == DBNull.Value) { return ""; }
            return Convert.ToString(o);
        }

        static object Nilai(string s)
        {
            if (string.IsNullOrEmpty(s)) { return DBNull.Value; }
            return s;
        }

        public static HasilTulisMaster Terapkan(SQLiteConnection c, MasterLaporan lap, bool tulis)
        {
            HasilTulisMaster h = new HasilTulisMaster();
            h.Ditulis = tulis;
            string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            SQLiteTransaction t = null;
            if (tulis) { t = c.BeginTransaction(); }
            try
            {
                foreach (MasterBaris b in lap.Baris)
                {
                    h.Calon++;
                    string status = b.Status == "konflik" ? "konflik" : "draf";
                    if (status == "konflik") { h.Konflik++; } else { h.Draf++; }
                    string nama = b.Nama == null ? "" : b.Nama;
                    string priv = b.Privilege.HasValue ? b.Privilege.Value.ToString() : "";
                    string kartu = b.NomorKartu == null ? "" : b.NomorKartu;
                    string dok = b.Dokumen == null ? "" : b.Dokumen;

                    bool ada = false;
                    bool sama = false;
                    string statusLama = "";
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama_mesin, privilege, nomor_kartu, dokumen_hris, status FROM user_master WHERE id_mesin = @i", c, t))
                    {
                        cmd.Parameters.AddWithValue("@i", b.IdMesin);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                ada = true;
                                statusLama = Teks(r.GetValue(4));
                                sama = Teks(r.GetValue(0)) == nama && Teks(r.GetValue(1)) == priv
                                    && Teks(r.GetValue(2)) == kartu && Teks(r.GetValue(3)) == dok
                                    && statusLama == status;
                            }
                        }
                    }

                    if (!ada)
                    {
                        h.Ditambah++;
                        if (tulis)
                        {
                            using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO user_master (id_mesin, nama_mesin, privilege, nomor_kartu, dokumen_hris, status, sumber, dibuat, diubah) VALUES (@i, @n, @p, @k, @d, @s, @u, @w, @w)", c, t))
                            {
                                cmd.Parameters.AddWithValue("@i", b.IdMesin);
                                cmd.Parameters.AddWithValue("@n", Nilai(nama));
                                cmd.Parameters.AddWithValue("@p", b.Privilege.HasValue ? (object)b.Privilege.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@k", Nilai(kartu));
                                cmd.Parameters.AddWithValue("@d", Nilai(dok));
                                cmd.Parameters.AddWithValue("@s", status);
                                cmd.Parameters.AddWithValue("@u", Sumber);
                                cmd.Parameters.AddWithValue("@w", waktu);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    else if (statusLama == "draf" || statusLama == "konflik")
                    {
                        if (sama)
                        {
                            h.TanpaPerubahan++;
                        }
                        else
                        {
                            h.Diperbarui++;
                            if (tulis)
                            {
                                using (SQLiteCommand cmd = new SQLiteCommand("UPDATE user_master SET nama_mesin = @n, privilege = @p, nomor_kartu = @k, dokumen_hris = @d, status = @s, diubah = @w WHERE id_mesin = @i", c, t))
                                {
                                    cmd.Parameters.AddWithValue("@i", b.IdMesin);
                                    cmd.Parameters.AddWithValue("@n", Nilai(nama));
                                    cmd.Parameters.AddWithValue("@p", b.Privilege.HasValue ? (object)b.Privilege.Value : DBNull.Value);
                                    cmd.Parameters.AddWithValue("@k", Nilai(kartu));
                                    cmd.Parameters.AddWithValue("@d", Nilai(dok));
                                    cmd.Parameters.AddWithValue("@s", status);
                                    cmd.Parameters.AddWithValue("@w", waktu);
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                    else
                    {
                        h.Dilewati++;
                    }
                }
                if (t != null) { t.Commit(); }
            }
            catch
            {
                if (t != null) { t.Rollback(); }
                throw;
            }
            finally
            {
                if (t != null) { t.Dispose(); }
            }
            return h;
        }
    }
}