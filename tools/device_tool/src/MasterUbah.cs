using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace HrisDeviceTool.Data
{
    public class MesinMaster
    {
        public string Mesin = "";
        public string Nama = "";
        public int? Privilege;
    }

    // Mengubah baris user_master dan mencatat setiap perubahan di master_log.
    // Tidak menyentuh mesin. Setiap aksi satu transaksi; bila ditolak, tidak ada yang berubah.
    // Mengembalikan "" bila berhasil, atau pesan alasan penolakan.
    public static class MasterUbah
    {
        public const int MaksNama = 100;
        public const int MaksPrivilege = 14;

        sealed class Kini
        {
            public bool Ada;
            public string Nama = "";
            public string Privilege = "";
            public string Status = "";
        }

        static string Rapi(string s)
        {
            if (s == null) { return ""; }
            return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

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

        static Kini Baca(SQLiteConnection c, SQLiteTransaction t, string id)
        {
            Kini k = new Kini();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama_mesin, privilege, status FROM user_master WHERE id_mesin = @i", c, t))
            {
                cmd.Parameters.AddWithValue("@i", id);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        k.Ada = true;
                        k.Nama = Teks(r.GetValue(0));
                        k.Privilege = Teks(r.GetValue(1));
                        k.Status = Teks(r.GetValue(2));
                    }
                }
            }
            return k;
        }

        static void Catat(SQLiteConnection c, SQLiteTransaction t, string waktu, string pengguna, string peran, string id, string kolom, string lama, string baru, string catatan)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @p, @i, @k, @l, @b, @c)", c, t))
            {
                cmd.Parameters.AddWithValue("@w", waktu);
                cmd.Parameters.AddWithValue("@u", Nilai(pengguna));
                cmd.Parameters.AddWithValue("@p", Nilai(peran));
                cmd.Parameters.AddWithValue("@i", id);
                cmd.Parameters.AddWithValue("@k", kolom);
                cmd.Parameters.AddWithValue("@l", Nilai(lama));
                cmd.Parameters.AddWithValue("@b", Nilai(baru));
                cmd.Parameters.AddWithValue("@c", Nilai(catatan));
                cmd.ExecuteNonQuery();
            }
        }

        static string Jalan(SQLiteConnection c, string id, Func<Kini, string> aturan, string namaBaru, int? privBaru,
            Func<Kini, string> statusBaru, string pengguna, string peran, string catatan)
        {
            if (string.IsNullOrEmpty(id)) { return "ID kosong."; }
            string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                Kini k = Baca(c, t, id);
                if (!k.Ada) { t.Rollback(); return "ID tidak ditemukan di master."; }
                string salah = aturan(k);
                if (salah.Length > 0) { t.Rollback(); return salah; }

                string status = statusBaru(k);
                string nama = namaBaru == null ? k.Nama : namaBaru;
                string priv = privBaru.HasValue ? privBaru.Value.ToString() : k.Privilege;

                using (SQLiteCommand cmd = new SQLiteCommand("UPDATE user_master SET nama_mesin = @n, privilege = @p, status = @s, diubah = @w WHERE id_mesin = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@n", Nilai(nama));
                    if (priv.Length == 0) { cmd.Parameters.AddWithValue("@p", DBNull.Value); } else { cmd.Parameters.AddWithValue("@p", int.Parse(priv)); }
                    cmd.Parameters.AddWithValue("@s", status);
                    cmd.Parameters.AddWithValue("@w", waktu);
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.ExecuteNonQuery();
                }
                if (nama != k.Nama) { Catat(c, t, waktu, pengguna, peran, id, "nama_mesin", k.Nama, nama, catatan); }
                if (priv != k.Privilege) { Catat(c, t, waktu, pengguna, peran, id, "privilege", k.Privilege, priv, catatan); }
                if (status != k.Status) { Catat(c, t, waktu, pengguna, peran, id, "status", k.Status, status, catatan); }
                t.Commit();
                return "";
            }
        }

        static string CekNama(string nama)
        {
            if (nama.Length == 0) { return "Nama tidak boleh kosong."; }
            if (nama.Length > MaksNama) { return "Nama terlalu panjang (maksimum " + MaksNama + " huruf)."; }
            return "";
        }

        // Isi atau koreksi nama. Baris draf menjadi manual; konflik harus lewat Selesaikan; nonaktif harus diaktifkan dulu.
        public static string UbahNama(SQLiteConnection c, string id, string namaBaru, string pengguna, string peran)
        {
            string nama = Rapi(namaBaru);
            string salah = CekNama(nama);
            if (salah.Length > 0) { return salah; }
            return Jalan(c, id,
                delegate(Kini k)
                {
                    if (k.Status == "konflik") { return "Baris berstatus konflik. Gunakan Selesaikan konflik."; }
                    if (k.Status == "nonaktif") { return "Baris nonaktif. Aktifkan dulu."; }
                    return "";
                },
                nama, null,
                delegate(Kini k) { return k.Status == "draf" ? "manual" : k.Status; },
                pengguna, peran, "ubah nama");
        }

        // Menetapkan nama dan privilege final. Status menjadi dikonfirmasi.
        public static string Selesaikan(SQLiteConnection c, string id, string namaBaru, int privilege, string pengguna, string peran)
        {
            string nama = Rapi(namaBaru);
            string salah = CekNama(nama);
            if (salah.Length > 0) { return salah; }
            if (privilege < 0 || privilege > MaksPrivilege) { return "Privilege harus 0 sampai " + MaksPrivilege + "."; }
            return Jalan(c, id,
                delegate(Kini k) { return k.Status == "nonaktif" ? "Baris nonaktif. Aktifkan dulu." : ""; },
                nama, privilege,
                delegate(Kini k) { return "dikonfirmasi"; },
                pengguna, peran, "selesaikan konflik");
        }

        // Menetapkan status dikonfirmasi tanpa mengubah nama dan privilege. Hanya draf atau manual, nama sah, privilege User (0).
        public static string Konfirmasi(SQLiteConnection c, string id, string pengguna, string peran)
        {
            return Jalan(c, id,
                delegate(Kini k)
                {
                    if (k.Status == "dikonfirmasi") { return "Sudah dikonfirmasi."; }
                    if (k.Status == "konflik") { return "Baris berstatus konflik. Gunakan Selesaikan konflik."; }
                    if (k.Status == "nonaktif") { return "Baris nonaktif. Aktifkan dulu."; }
                    if (k.Status != "draf" && k.Status != "manual") { return "Status tidak dikenal: " + k.Status; }
                    string salah = CekNama(Rapi(k.Nama));
                    if (salah.Length > 0) { return salah; }
                    if (k.Privilege != "0") { return "Privilege bukan User. Gunakan Selesaikan konflik."; }
                    return "";
                },
                null, null,
                delegate(Kini k) { return "dikonfirmasi"; },
                pengguna, peran, "konfirmasi terpilih");
        }

        public const int MaksKonfirmasi = 50;

        // Mengembalikan "" bila diproses (lihat berhasil dan dilewati), atau pesan bila seluruh permintaan ditolak.
        public static string KonfirmasiBanyak(SQLiteConnection c, List<string> ids, string pengguna, string peran, List<string> dilewati, out int berhasil)
        {
            berhasil = 0;
            if (ids == null || ids.Count == 0) { return "Tidak ada ID dipilih."; }
            HashSet<string> unik = new HashSet<string>();
            List<string> daftar = new List<string>();
            foreach (string s in ids)
            {
                string id = (s ?? "").Trim();
                if (id.Length > 0 && unik.Add(id)) { daftar.Add(id); }
            }
            if (daftar.Count == 0) { return "Tidak ada ID dipilih."; }
            if (daftar.Count > MaksKonfirmasi) { return "Terlalu banyak: " + daftar.Count + " ID (maksimum " + MaksKonfirmasi + " per klik). Tidak ada yang diubah."; }
            foreach (string id in daftar)
            {
                string hasil = Konfirmasi(c, id, pengguna, peran);
                if (hasil.Length == 0) { berhasil++; }
                else if (dilewati != null) { dilewati.Add(id + ": " + hasil); }
            }
            return "";
        }

        public static string Nonaktifkan(SQLiteConnection c, string id, string pengguna, string peran)
        {
            return Jalan(c, id,
                delegate(Kini k) { return k.Status == "nonaktif" ? "Baris sudah nonaktif." : ""; },
                null, null,
                delegate(Kini k) { return "nonaktif"; },
                pengguna, peran, "nonaktifkan");
        }

        public static string Aktifkan(SQLiteConnection c, string id, string pengguna, string peran)
        {
            return Jalan(c, id,
                delegate(Kini k) { return k.Status != "nonaktif" ? "Baris tidak berstatus nonaktif." : ""; },
                null, null,
                delegate(Kini k) { return "draf"; },
                pengguna, peran, "aktifkan");
        }

        // Nilai per mesin dari snapshot user_mesin, untuk dialog penyelesaian konflik.
        public static List<MesinMaster> RincianMesin(SQLiteConnection c, string id)
        {
            List<MesinMaster> hasil = new List<MesinMaster>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT mesin, nama, privilege FROM user_mesin WHERE id_mesin = @i ORDER BY mesin", c))
            {
                cmd.Parameters.AddWithValue("@i", id);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        MesinMaster m = new MesinMaster();
                        m.Mesin = Teks(r.GetValue(0));
                        m.Nama = Rapi(Teks(r.GetValue(1)));
                        if (!r.IsDBNull(2)) { m.Privilege = Convert.ToInt32(r.GetValue(2)); }
                        hasil.Add(m);
                    }
                }
            }
            return hasil;
        }
    }
}