using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Web.Script.Serialization;

namespace HrisDeviceTool.Data
{
    public class KaryawanHrisBaris
    {
        public string Dokumen = "";
        public string IdFinger = "";
        public string NoInduk = "";
        public string Nama = "";
        public string Jabatan = "";
        public string Department = "";
        public string Grup = "";
    }

    public class DepartmentHrisBaris
    {
        public string Kode = "";
        public string Nama = "";
        public string Company = "";
        public string Induk = "";
        public int IsGroup;
        public int Aktif;
    }

    public class SalinanHris
    {
        public List<KaryawanHrisBaris> Karyawan = new List<KaryawanHrisBaris>();
        public List<DepartmentHrisBaris> Department = new List<DepartmentHrisBaris>();
        public List<string> Peringatan = new List<string>();
    }

    // Salinan karyawan dan department dari HRIS: membaca balasan server dan menyimpannya ke database lokal.
    // Tidak menyentuh jaringan maupun mesin.
    public static class KaryawanDb
    {
        static IDictionary<string, object> Objek(object o, string nama)
        {
            IDictionary<string, object> d = o as IDictionary<string, object>;
            if (d == null) { throw new FormatException("Balasan server tidak sesuai: bagian \"" + nama + "\" tidak ada."); }
            return d;
        }

        static object Ambil(IDictionary<string, object> d, string kunci)
        {
            object v;
            if (!d.TryGetValue(kunci, out v)) { throw new FormatException("Balasan server tidak sesuai: \"" + kunci + "\" tidak ada."); }
            return v;
        }

        static IList Daftar(object o, string nama)
        {
            IList l = o as IList;
            if (l == null) { throw new FormatException("Balasan server tidak sesuai: \"" + nama + "\" bukan daftar."); }
            return l;
        }

        static string Teks(object o)
        {
            return o == null ? "" : Convert.ToString(o, CultureInfo.InvariantCulture).Trim();
        }

        static int Angka(object o)
        {
            return o == null ? 0 : Convert.ToInt32(o, CultureInfo.InvariantCulture);
        }

        static IList BacaTabel(string json, string[] perlu, int[] pos, List<string> peringatan, out int jumlahKolom)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            IDictionary<string, object> akar = Objek(js.DeserializeObject(json), "akar");
            IDictionary<string, object> m = Objek(Ambil(akar, "message"), "message");
            List<string> kolom = new List<string>();
            foreach (object kk in Daftar(Ambil(m, "kolom"), "kolom")) { kolom.Add(Teks(kk)); }
            for (int i = 0; i < perlu.Length; i++)
            {
                pos[i] = kolom.IndexOf(perlu[i]);
                if (pos[i] < 0) { throw new FormatException("Kolom \"" + perlu[i] + "\" tidak ada di balasan server."); }
            }
            object p;
            if (m.TryGetValue("peringatan", out p) && p != null)
            {
                foreach (object x in Daftar(p, "peringatan")) { peringatan.Add(Teks(x)); }
            }
            jumlahKolom = kolom.Count;
            return Daftar(Ambil(m, "baris"), "baris");
        }

        public static void BacaKaryawan(string json, SalinanHris h)
        {
            string[] perlu = new string[] { "dokumen", "id_finger", "no_induk", "nama", "jabatan", "department", "grup" };
            int[] p = new int[perlu.Length];
            int n;
            IList baris = BacaTabel(json, perlu, p, h.Peringatan, out n);
            Dictionary<string, bool> ada = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (object o in baris)
            {
                IList r = Daftar(o, "isi baris");
                if (r.Count != n) { throw new FormatException("Jumlah kolom pada satu baris karyawan tidak sama."); }
                KaryawanHrisBaris k = new KaryawanHrisBaris();
                k.Dokumen = Teks(r[p[0]]);
                k.IdFinger = Teks(r[p[1]]);
                k.NoInduk = Teks(r[p[2]]);
                k.Nama = Teks(r[p[3]]);
                k.Jabatan = Teks(r[p[4]]);
                k.Department = Teks(r[p[5]]);
                k.Grup = Teks(r[p[6]]);
                if (k.Dokumen.Length == 0 || k.IdFinger.Length == 0)
                {
                    throw new FormatException("Baris karyawan tidak sah (dokumen atau ID Finger kosong).");
                }
                if (ada.ContainsKey(k.Dokumen)) { throw new FormatException("Dokumen ganda dari server: " + k.Dokumen); }
                ada[k.Dokumen] = true;
                h.Karyawan.Add(k);
            }
        }

        public static void BacaDepartment(string json, SalinanHris h)
        {
            string[] perlu = new string[] { "kode", "nama", "company", "induk", "is_group", "is_active" };
            int[] p = new int[perlu.Length];
            int n;
            IList baris = BacaTabel(json, perlu, p, h.Peringatan, out n);
            Dictionary<string, bool> ada = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (object o in baris)
            {
                IList r = Daftar(o, "isi baris");
                if (r.Count != n) { throw new FormatException("Jumlah kolom pada satu baris department tidak sama."); }
                DepartmentHrisBaris d = new DepartmentHrisBaris();
                d.Kode = Teks(r[p[0]]);
                d.Nama = Teks(r[p[1]]);
                d.Company = Teks(r[p[2]]);
                d.Induk = Teks(r[p[3]]);
                d.IsGroup = Angka(r[p[4]]);
                d.Aktif = Angka(r[p[5]]);
                if (d.Kode.Length == 0) { throw new FormatException("Baris department tidak sah (kode kosong)."); }
                if (ada.ContainsKey(d.Kode)) { throw new FormatException("Department ganda dari server: " + d.Kode); }
                ada[d.Kode] = true;
                h.Department.Add(d);
            }
        }

        static void Jalan(SQLiteConnection c, SQLiteTransaction t, string sql, params object[] nilai)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
            {
                for (int i = 0; i < nilai.Length; i++) { cmd.Parameters.AddWithValue("@p" + i, nilai[i]); }
                cmd.ExecuteNonQuery();
            }
        }

        // Mengganti seluruh salinan karyawan dan department HRIS. Satu transaksi: bila gagal, data lama tetap utuh.
        public static void Simpan(SQLiteConnection c, SalinanHris h, DateTime sekarang)
        {
            if (h.Karyawan.Count == 0) { throw new InvalidOperationException("Server tidak mengirim satu pun karyawan. Data lama tidak diubah."); }
            if (h.Department.Count == 0) { throw new InvalidOperationException("Server tidak mengirim satu pun department. Data lama tidak diubah."); }
            string waktu = sekarang.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                Jalan(c, t, "DELETE FROM karyawan_hris");
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO karyawan_hris (dokumen, nama, id_finger, no_induk, department, status, disalin, jabatan, grup) "
                    + "VALUES (@a, @b, @c, @d, @e, @f, @g, @h, @i)", c, t))
                {
                    string[] kolom = new string[] { "@a", "@b", "@c", "@d", "@e", "@f", "@g", "@h", "@i" };
                    foreach (string n in kolom) { cmd.Parameters.Add(new SQLiteParameter(n)); }
                    foreach (KaryawanHrisBaris k in h.Karyawan)
                    {
                        object[] v = new object[] { k.Dokumen, k.Nama, k.IdFinger, k.NoInduk, k.Department, "Aktif", waktu, k.Jabatan, k.Grup };
                        for (int i = 0; i < v.Length; i++) { cmd.Parameters[i].Value = v[i]; }
                        cmd.ExecuteNonQuery();
                    }
                }
                Jalan(c, t, "DELETE FROM department_hris");
                using (SQLiteCommand cmd2 = new SQLiteCommand(
                    "INSERT INTO department_hris (nama, induk, aktif, disalin, nama_tampil, company, is_group) "
                    + "VALUES (@a, @b, @c, @d, @e, @f, @g)", c, t))
                {
                    string[] kolom2 = new string[] { "@a", "@b", "@c", "@d", "@e", "@f", "@g" };
                    foreach (string n in kolom2) { cmd2.Parameters.Add(new SQLiteParameter(n)); }
                    foreach (DepartmentHrisBaris d in h.Department)
                    {
                        object[] v = new object[] { d.Kode, d.Induk, d.Aktif, waktu, d.Nama, d.Company, d.IsGroup };
                        for (int i = 0; i < v.Length; i++) { cmd2.Parameters[i].Value = v[i]; }
                        cmd2.ExecuteNonQuery();
                    }
                }
                Jalan(c, t, "INSERT INTO salin_karyawan (waktu, karyawan, department, peringatan) VALUES (@p0, @p1, @p2, @p3)",
                    waktu, h.Karyawan.Count, h.Department.Count, string.Join("; ", h.Peringatan.ToArray()));
                t.Commit();
            }
        }
    }
}