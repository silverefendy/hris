using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class DkBaris
    {
        public string Id = "";        // ID mesin = ID Finger
        public string Nama = "";
        public string Dokumen = "";   // kosong: tidak ada di salinan HRIS
        public string Hris = "";      // kode department di HRIS
        public string Alat = "";      // department lokal yang belum sama dengan HRIS
        public string Status = "";
        public string Pakai = "";     // "", DeptKaryawan.PakaiHris, DeptKaryawan.PakaiAlat
        public string Hasil = "";
    }

    // Banding dan kirim department karyawan. Kolom user_master.department hanya menyimpan nilai
    // yang berbeda dari HRIS; kosong berarti ikut HRIS.
    public static class DeptKaryawan
    {
        public const string PakaiHris = "HRIS";
        public const string PakaiAlat = "Device Tool";
        public const string TidakAda = "Tidak ada di HRIS";
        public const string Beda = "Beda";
        public const string IsiHris = "HRIS kosong";
        public const string Kosong = "Belum ada department";
        public const string Sama = "Sama";
        const string Jalur = "/api/method/hris.hris_attendance.integrations.karyawan_department_api.simpan_department_karyawan";
        const int PerKiriman = 100;

        public static void Nilai(DkBaris b)
        {
            b.Pakai = "";
            if (b.Dokumen.Length == 0) { b.Status = TidakAda; return; }
            if (b.Alat.Length == 0) { b.Status = b.Hris.Length == 0 ? Kosong : Sama; return; }
            if (b.Hris.Length == 0) { b.Status = IsiHris; b.Pakai = PakaiAlat; return; }
            if (string.Equals(b.Alat, b.Hris, StringComparison.Ordinal)) { b.Status = Sama; return; }
            b.Status = Beda;
        }

        public static List<DkBaris> Baca(SQLiteConnection c)
        {
            List<DkBaris> daftar = new List<DkBaris>();
            string sql = "SELECT m.id_mesin, COALESCE(NULLIF(TRIM(k.nama), ''), m.nama_mesin, ''), COALESCE(k.dokumen, ''), "
                + "COALESCE(k.department, ''), COALESCE(TRIM(m.department), '') FROM user_master m "
                + "LEFT JOIN karyawan_hris k ON k.id_finger = m.id_mesin "
                + "WHERE m.status <> 'nonaktif' ORDER BY LENGTH(m.id_mesin), m.id_mesin";
            using (SQLiteCommand q = new SQLiteCommand(sql, c))
            using (SQLiteDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    DkBaris b = new DkBaris();
                    b.Id = Convert.ToString(r.GetValue(0));
                    b.Nama = Convert.ToString(r.GetValue(1));
                    b.Dokumen = Convert.ToString(r.GetValue(2));
                    b.Hris = Convert.ToString(r.GetValue(3));
                    b.Alat = Convert.ToString(r.GetValue(4));
                    Nilai(b);
                    daftar.Add(b);
                }
            }
            return daftar;
        }

        // Mengubah nilai lokal (kosong = ikut HRIS) dan mencatatnya di master_log.
        public static void SetLokal(SQLiteConnection c, string id, string baru, string pengguna, string peran, string catatan)
        {
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                string lama = "";
                using (SQLiteCommand q = new SQLiteCommand("SELECT COALESCE(department, '') FROM user_master WHERE id_mesin = @i", c, t))
                {
                    q.Parameters.AddWithValue("@i", id);
                    lama = Convert.ToString(q.ExecuteScalar());
                }
                if (lama == baru) { t.Rollback(); return; }
                string waktu = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                using (SQLiteCommand u = new SQLiteCommand("UPDATE user_master SET department = @d, diubah = @w WHERE id_mesin = @i", c, t))
                {
                    u.Parameters.AddWithValue("@d", baru.Length == 0 ? (object)DBNull.Value : baru);
                    u.Parameters.AddWithValue("@w", waktu);
                    u.Parameters.AddWithValue("@i", id);
                    u.ExecuteNonQuery();
                }
                using (SQLiteCommand l = new SQLiteCommand("INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) "
                    + "VALUES (@w, @u, @p, @i, 'department', @l, @b, @c)", c, t))
                {
                    l.Parameters.AddWithValue("@w", waktu);
                    l.Parameters.AddWithValue("@u", pengguna);
                    l.Parameters.AddWithValue("@p", peran);
                    l.Parameters.AddWithValue("@i", id);
                    l.Parameters.AddWithValue("@l", lama);
                    l.Parameters.AddWithValue("@b", baru);
                    l.Parameters.AddWithValue("@c", catatan);
                    l.ExecuteNonQuery();
                }
                t.Commit();
            }
        }

        // Setelah server menerima: salinan HRIS lokal diperbarui.
        public static void SetSalinanHris(SQLiteConnection c, string dokumen, string department)
        {
            using (SQLiteCommand u = new SQLiteCommand("UPDATE karyawan_hris SET department = @d WHERE dokumen = @k", c))
            {
                u.Parameters.AddWithValue("@d", department);
                u.Parameters.AddWithValue("@k", dokumen);
                u.ExecuteNonQuery();
            }
        }

        // uji = true: server hanya memeriksa. b.Hasil diisi "status|pesan". Mengembalikan "" atau pesan galat.
        public static string Kirim(Store st, List<DkBaris> daftar, bool uji, string oleh)
        {
            string url = (st.Data.UrlHris ?? "").Trim().TrimEnd('/');
            string token = HrisToken.Ambil(st);
            if (url.Length == 0 || token == null) { return "Alamat server atau token belum ada di PC ini."; }
            KirimHris.SiapkanJaringan(url);
            foreach (DkBaris b in daftar) { b.Hasil = ""; }
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            for (int awal = 0; awal < daftar.Count; awal += PerKiriman)
            {
                List<DkBaris> potong = daftar.GetRange(awal, Math.Min(PerKiriman, daftar.Count - awal));
                List<object> perubahan = new List<object>();
                foreach (DkBaris b in potong)
                {
                    Dictionary<string, object> d = new Dictionary<string, object>();
                    d["dokumen"] = b.Dokumen;
                    d["id_finger"] = b.Id;
                    d["department"] = b.Alat;
                    d["lama"] = b.Hris;
                    perubahan.Add(d);
                }
                Dictionary<string, object> badan = new Dictionary<string, object>();
                badan["perubahan"] = perubahan;
                badan["uji"] = uji ? 1 : 0;
                badan["oleh"] = oleh ?? "";
                int kode;
                string r = KirimHris.Post(url + Jalur, token, js.Serialize(badan), 120000, out kode);
                if (kode != 200)
                {
                    if (kode == 401) { return "Token ditolak (HTTP 401). Jangan diulang berkali-kali, periksa token dulu."; }
                    Match m = Regex.Match(r ?? "", "\"exception\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    return "Server menolak (HTTP " + kode + "): " + KirimHris.Potong(m.Success ? m.Groups[1].Value : r, 400);
                }
                try
                {
                    IDictionary<string, object> akar = (IDictionary<string, object>)js.DeserializeObject(r);
                    IDictionary<string, object> pesan = (IDictionary<string, object>)akar["message"];
                    IList baris = (IList)pesan["hasil"];
                    if (baris.Count != potong.Count) { return "Balasan server tidak sesuai (jumlah hasil berbeda)."; }
                    for (int i = 0; i < potong.Count; i++)
                    {
                        IDictionary<string, object> h = (IDictionary<string, object>)baris[i];
                        potong[i].Hasil = Convert.ToString(h["status"]) + "|" + Convert.ToString(h["pesan"]);
                    }
                }
                catch (Exception ex) { return "Balasan server tidak terbaca: " + ex.Message; }
            }
            return "";
        }
    }
}