using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Web.Script.Serialization;

namespace HrisDeviceTool.Data
{
    // Membuat karyawan baru sebagai baris user_master (lokal). Tidak menyentuh server dan tidak menyentuh mesin.
    // ID dihitung otomatis: angka terbesar di bawah BatasAtas + 1 (minimal NomorAwal).
    public static class MasterBaru
    {
        public const long BatasAtas = 99000;
        public const long NomorAwal = 10001;

        static string Rapi(string s)
        {
            if (s == null) { return ""; }
            return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static object Nilai(string s)
        {
            if (string.IsNullOrEmpty(s)) { return DBNull.Value; }
            return s;
        }

        static long Terbesar(SQLiteConnection c, SQLiteTransaction t, string tabel, string kolom)
        {
            string sql = "SELECT MAX(CAST(" + kolom + " AS INTEGER)) FROM " + tabel + " WHERE " + kolom + " GLOB '[0-9]*' AND " + kolom
                + " NOT GLOB '*[^0-9]*' AND CAST(" + kolom + " AS INTEGER) < " + BatasAtas;
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
            {
                object o = cmd.ExecuteScalar();
                if (o == null || o == DBNull.Value) { return 0; }
                return Convert.ToInt64(o);
            }
        }

        // Angka terbesar (di bawah BatasAtas) dari user_master, user_mesin, dan karyawan_hris.
        public static long TerbesarLokal(SQLiteConnection c)
        {
            return TerbesarLokal(c, null);
        }

        static long TerbesarLokal(SQLiteConnection c, SQLiteTransaction t)
        {
            long a = Terbesar(c, t, "user_master", "id_mesin");
            long b = Terbesar(c, t, "user_mesin", "id_mesin");
            long d = Terbesar(c, t, "karyawan_hris", "id_finger");
            return Math.Max(a, Math.Max(b, d));
        }

        static bool Dipakai(SQLiteConnection c, SQLiteTransaction t, string id)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT 1 FROM user_master WHERE id_mesin = @i UNION ALL SELECT 1 FROM user_mesin WHERE id_mesin = @i UNION ALL SELECT 1 FROM karyawan_hris WHERE id_finger = @i LIMIT 1", c, t))
            {
                cmd.Parameters.AddWithValue("@i", id);
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value;
            }
        }

        static string Berikutnya(SQLiteConnection c, SQLiteTransaction t, long terbesarLain, out string pesan)
        {
            pesan = "";
            long terbesar = Math.Max(TerbesarLokal(c, t), terbesarLain);
            long k = Math.Max(terbesar + 1, NomorAwal);
            while (k < BatasAtas && Dipakai(c, t, k.ToString())) { k++; }
            if (k >= BatasAtas)
            {
                pesan = "Rentang ID habis: nomor berikutnya tidak boleh " + BatasAtas + " atau lebih.";
                return "";
            }
            return k.ToString();
        }

        // Membaca jawaban get_id_finger_berikutnya: {"message": {"terbesar": 12273, "site": "..."}}. Tanpa jaringan.
        public static bool BacaJawabanServer(string json, out long terbesar, out string site)
        {
            terbesar = 0;
            site = "";
            if (string.IsNullOrEmpty(json)) { return false; }
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                Dictionary<string, object> akar = js.DeserializeObject(json) as Dictionary<string, object>;
                if (akar == null || !akar.ContainsKey("message")) { return false; }
                Dictionary<string, object> m = akar["message"] as Dictionary<string, object>;
                if (m == null || !m.ContainsKey("terbesar") || m["terbesar"] == null) { return false; }
                long t = Convert.ToInt64(m["terbesar"]);
                if (t < 0) { return false; }
                terbesar = t;
                if (m.ContainsKey("site") && m["site"] != null) { site = Convert.ToString(m["site"]); }
                return true;
            }
            catch (Exception)
            {
                terbesar = 0;
                site = "";
                return false;
            }
        }

        // ID berikutnya. terbesarLain = angka terbesar dari sumber lain (misalnya server), 0 bila tidak ada.
        public static string IdBerikutnya(SQLiteConnection c, long terbesarLain, out string pesan)
        {
            return Berikutnya(c, null, terbesarLain, out pesan);
        }

        // Department yang boleh dipilih: bukan grup dan aktif. Setiap elemen: {nama, nama tampil}.
        public static List<string[]> DaftarDepartment(SQLiteConnection c)
        {
            List<string[]> hasil = new List<string[]>();
            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT nama, COALESCE(NULLIF(nama_tampil, ''), nama) AS tampil FROM department_hris WHERE COALESCE(is_group, 0) = 0 AND COALESCE(aktif, 1) <> 0 ORDER BY tampil", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { hasil.Add(new string[] { Convert.ToString(r.GetValue(0)), Convert.ToString(r.GetValue(1)) }); }
            }
            return hasil;
        }

        static bool Ada(SQLiteConnection c, SQLiteTransaction t, string sql, string nilai)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
            {
                cmd.Parameters.AddWithValue("@n", nilai);
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value;
            }
        }

        // Membuat baris karyawan baru berstatus manual (sumber aplikasi). Mengembalikan "" bila berhasil,
        // atau alasan penolakan. idBaru berisi ID yang dipakai bila berhasil.
        public static string Buat(SQLiteConnection c, string nama, string noInduk, string department, string pengguna, string peran,
            long terbesarLain, out string idBaru)
        {
            idBaru = "";
            string n = Rapi(nama);
            if (n.Length == 0) { return "Nama tidak boleh kosong."; }
            if (n.Length > MasterUbah.MaksNama) { return "Nama terlalu panjang (maksimum " + MasterUbah.MaksNama + " huruf)."; }
            string induk = Rapi(noInduk);
            string dept = Rapi(department);
            string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            using (SQLiteTransaction t = c.BeginTransaction())
            {
                if (induk.Length > 0)
                {
                    if (Ada(c, t, "SELECT 1 FROM user_master WHERE LOWER(no_induk) = LOWER(@n) UNION ALL SELECT 1 FROM karyawan_hris WHERE LOWER(no_induk) = LOWER(@n) LIMIT 1", induk))
                    {
                        t.Rollback();
                        return "No Induk sudah dipakai.";
                    }
                }
                if (dept.Length > 0)
                {
                    bool layak = false;
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT COALESCE(is_group, 0), COALESCE(aktif, 1) FROM department_hris WHERE nama = @d", c, t))
                    {
                        cmd.Parameters.AddWithValue("@d", dept);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read()) { layak = Convert.ToInt32(r.GetValue(0)) == 0 && Convert.ToInt32(r.GetValue(1)) != 0; }
                        }
                    }
                    if (!layak) { t.Rollback(); return "Department tidak ditemukan atau bukan department akhir yang aktif."; }
                }

                string pesan;
                string id = Berikutnya(c, t, terbesarLain, out pesan);
                if (id.Length == 0) { t.Rollback(); return pesan; }

                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO user_master (id_mesin, nama_mesin, privilege, status, sumber, dibuat, diubah, no_induk, department) VALUES (@i, @n, 0, 'manual', 'aplikasi', @w, @w, @ni, @d)", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@n", n);
                    cmd.Parameters.AddWithValue("@w", waktu);
                    cmd.Parameters.AddWithValue("@ni", Nilai(induk));
                    cmd.Parameters.AddWithValue("@d", Nilai(dept));
                    cmd.ExecuteNonQuery();
                }
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @p, @i, 'baris_baru', NULL, @n, @c)", c, t))
                {
                    cmd.Parameters.AddWithValue("@w", waktu);
                    cmd.Parameters.AddWithValue("@u", Nilai(pengguna));
                    cmd.Parameters.AddWithValue("@p", Nilai(peran));
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.Parameters.AddWithValue("@n", n);
                    cmd.Parameters.AddWithValue("@c", "karyawan baru; no induk=" + (induk.Length == 0 ? "-" : induk) + "; department=" + (dept.Length == 0 ? "-" : dept));
                    cmd.ExecuteNonQuery();
                }
                t.Commit();
                idBaru = id;
                return "";
            }
        }
    }
}