using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;

namespace HrisDeviceTool.Data
{
    // Satu baris di tab Department: gabungan cermin HRIS dan perubahan lokal yang belum diunggah.
    public class DeptBaris
    {
        public string Kode = "";      // nama dokumen HRIS; kosong untuk department baru lokal
        public string Nama = "";      // department_name
        public string Company = "";
        public string Induk = "";
        public int IsGroup;
        public int Aktif = 1;
        public string Status = "Sinkron";
        public string Catatan = "";
        public long IdUbah;           // id baris department_ubah bila ada perubahan lokal
        public int Kedalaman;
    }

    // Satu baris perubahan lokal yang menunggu diunggah.
    public class DeptUbah
    {
        public long Id;
        public string Aksi = "";      // baru | ubah
        public string Kode = "";
        public string Nama = "";
        public string Company = "";
        public string Induk = "";
        public int IsGroup;
        public int Aktif = 1;
        public string Status = "";    // menunggu | gagal | terunggah
        public string Pesan = "";
    }

    // Department di database lokal. Cermin HRIS (department_hris) hanya diganti saat Tarik dari HRIS;
    // perubahan lokal disimpan terpisah di department_ubah. Tidak menyentuh jaringan.
    public static class DepartmentDb
    {
        public const string StatusSinkron = "Sinkron";
        public const string StatusDiubah = "Diubah lokal";
        public const string StatusBaru = "Baru lokal";
        public const string StatusGagal = "Gagal unggah";

        static string Teks(object o)
        {
            if (o == null || o is DBNull) { return ""; }
            return Convert.ToString(o, CultureInfo.InvariantCulture).Trim();
        }

        static int Angka(object o)
        {
            if (o == null || o is DBNull) { return 0; }
            int n;
            return int.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), out n) ? n : 0;
        }

        static string Waktu(DateTime t)
        {
            return t.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        static void Jalan(SQLiteConnection c, SQLiteTransaction t, string sql, params object[] nilai)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
            {
                for (int i = 0; i < nilai.Length; i++) { cmd.Parameters.AddWithValue("@p" + i, nilai[i]); }
                cmd.ExecuteNonQuery();
            }
        }

        static List<DeptBaris> BacaCermin(SQLiteConnection c)
        {
            List<DeptBaris> l = new List<DeptBaris>();
            using (SQLiteCommand q = new SQLiteCommand("SELECT nama, nama_tampil, company, induk, is_group, aktif FROM department_hris", c))
            using (SQLiteDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    DeptBaris d = new DeptBaris();
                    d.Kode = Teks(r.GetValue(0));
                    d.Nama = Teks(r.GetValue(1));
                    if (d.Nama.Length == 0) { d.Nama = d.Kode; }
                    d.Company = Teks(r.GetValue(2));
                    d.Induk = Teks(r.GetValue(3));
                    d.IsGroup = Angka(r.GetValue(4));
                    d.Aktif = Angka(r.GetValue(5));
                    l.Add(d);
                }
            }
            return l;
        }

        static Dictionary<string, DeptBaris> PetaCermin(SQLiteConnection c)
        {
            Dictionary<string, DeptBaris> peta = new Dictionary<string, DeptBaris>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris d in BacaCermin(c)) { peta[d.Kode] = d; }
            return peta;
        }

        // Perubahan yang belum terunggah (menunggu atau gagal), urut waktu.
        public static List<DeptUbah> Menunggu(SQLiteConnection c)
        {
            List<DeptUbah> l = new List<DeptUbah>();
            using (SQLiteCommand q = new SQLiteCommand(
                "SELECT id, aksi, kode, nama, company, induk, is_group, aktif, status, pesan FROM department_ubah "
                + "WHERE status IN ('menunggu', 'gagal') ORDER BY id", c))
            using (SQLiteDataReader r = q.ExecuteReader())
            {
                while (r.Read())
                {
                    DeptUbah u = new DeptUbah();
                    u.Id = Convert.ToInt64(r.GetValue(0));
                    u.Aksi = Teks(r.GetValue(1));
                    u.Kode = Teks(r.GetValue(2));
                    u.Nama = Teks(r.GetValue(3));
                    u.Company = Teks(r.GetValue(4));
                    u.Induk = Teks(r.GetValue(5));
                    u.IsGroup = Angka(r.GetValue(6));
                    u.Aktif = Angka(r.GetValue(7));
                    u.Status = Teks(r.GetValue(8));
                    u.Pesan = Teks(r.GetValue(9));
                    l.Add(u);
                }
            }
            return l;
        }

        // Seluruh baris untuk ditampilkan: cermin + perubahan lokal, tersusun sebagai pohon.
        public static List<DeptBaris> Baca(SQLiteConnection c)
        {
            List<DeptBaris> cermin = BacaCermin(c);
            Dictionary<string, DeptBaris> peta = new Dictionary<string, DeptBaris>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris cm in cermin) { peta[cm.Kode] = cm; }
            List<DeptBaris> semua = new List<DeptBaris>(cermin);
            foreach (DeptUbah u in Menunggu(c))
            {
                if (u.Aksi == "ubah")
                {
                    DeptBaris dd;
                    if (!peta.TryGetValue(u.Kode, out dd)) { continue; }
                    dd.Induk = u.Induk;
                    dd.Aktif = u.Aktif;
                    dd.Status = (u.Status == "gagal") ? StatusGagal : StatusDiubah;
                    dd.Catatan = u.Pesan;
                    dd.IdUbah = u.Id;
                }
                else
                {
                    DeptBaris b = new DeptBaris();
                    b.Nama = u.Nama;
                    b.Company = u.Company;
                    b.Induk = u.Induk;
                    b.IsGroup = u.IsGroup;
                    b.Aktif = u.Aktif;
                    b.Status = (u.Status == "gagal") ? StatusGagal : StatusBaru;
                    b.Catatan = u.Pesan;
                    b.IdUbah = u.Id;
                    semua.Add(b);
                }
            }
            return Urut(semua);
        }

        static List<DeptBaris> Urut(List<DeptBaris> semua)
        {
            HashSet<string> kodeAda = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris d in semua) { if (d.Kode.Length > 0) { kodeAda.Add(d.Kode); } }
            Dictionary<string, List<DeptBaris>> anak = new Dictionary<string, List<DeptBaris>>(StringComparer.OrdinalIgnoreCase);
            List<DeptBaris> akar = new List<DeptBaris>();
            foreach (DeptBaris d in semua)
            {
                if (d.Induk.Length == 0 || !kodeAda.Contains(d.Induk)) { akar.Add(d); continue; }
                List<DeptBaris> l;
                if (!anak.TryGetValue(d.Induk, out l)) { l = new List<DeptBaris>(); anak[d.Induk] = l; }
                l.Add(d);
            }
            Comparison<DeptBaris> banding = delegate (DeptBaris p, DeptBaris q)
            {
                return string.Compare(p.Nama, q.Nama, StringComparison.OrdinalIgnoreCase);
            };
            akar.Sort(banding);
            List<DeptBaris> hasil = new List<DeptBaris>();
            HashSet<string> sudah = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris ak in akar) { Tambahkan(ak, 0, anak, banding, hasil, sudah); }
            foreach (DeptBaris sisa in semua)
            {
                if (sisa.Kode.Length > 0 && !sudah.Contains(sisa.Kode)) { sisa.Kedalaman = 0; hasil.Add(sisa); }
            }
            return hasil;
        }

        static void Tambahkan(DeptBaris d, int dalam, Dictionary<string, List<DeptBaris>> anak,
            Comparison<DeptBaris> banding, List<DeptBaris> hasil, HashSet<string> sudah)
        {
            if (d.Kode.Length > 0 && !sudah.Add(d.Kode)) { return; }
            d.Kedalaman = dalam;
            hasil.Add(d);
            if (d.Kode.Length == 0) { return; }
            List<DeptBaris> l;
            if (anak.TryGetValue(d.Kode, out l))
            {
                l.Sort(banding);
                foreach (DeptBaris x in l) { Tambahkan(x, dalam + 1, anak, banding, hasil, sudah); }
            }
        }

        public static List<string> DaftarCompany(SQLiteConnection c)
        {
            List<string> l = new List<string>();
            HashSet<string> lihat = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris d in BacaCermin(c)) { if (d.Company.Length > 0 && lihat.Add(d.Company)) { l.Add(d.Company); } }
            l.Sort(StringComparer.OrdinalIgnoreCase);
            return l;
        }

        // Kode department berstatus Is Group (calon induk).
        public static List<string> DaftarGrup(SQLiteConnection c)
        {
            List<string> l = new List<string>();
            foreach (DeptBaris d in BacaCermin(c)) { if (d.IsGroup != 0) { l.Add(d.Kode); } }
            l.Sort(StringComparer.OrdinalIgnoreCase);
            return l;
        }

        public static string TerakhirDisalin(SQLiteConnection c)
        {
            using (SQLiteCommand q = new SQLiteCommand("SELECT MAX(disalin) FROM department_hris", c))
            {
                return Teks(q.ExecuteScalar());
            }
        }

        // Mengembalikan "" bila tersimpan, atau pesan galat. idUbah > 0 berarti mengedit perubahan baru yang sudah ada.
        public static string SimpanBaru(SQLiteConnection c, long idUbah, string nama, string company, string induk,
            int isGroup, int aktif, string oleh)
        {
            nama = (nama ?? "").Trim();
            company = (company ?? "").Trim();
            induk = (induk ?? "").Trim();
            if (nama.Length == 0) { return "Nama department wajib diisi."; }
            if (company.Length == 0) { return "Company wajib diisi."; }
            if (induk.Length == 0) { return "Induk wajib dipilih."; }
            Dictionary<string, DeptBaris> peta = PetaCermin(c);
            DeptBaris ind;
            if (!peta.TryGetValue(induk, out ind)) { return "Induk tidak ada di salinan HRIS. Tarik dari HRIS dulu."; }
            if (ind.IsGroup == 0) { return "Induk harus department berstatus Is Group."; }
            foreach (DeptBaris d in peta.Values)
            {
                if (string.Equals(d.Nama, nama, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(d.Company, company, StringComparison.OrdinalIgnoreCase))
                {
                    return "Department \"" + nama + "\" sudah ada untuk company ini.";
                }
            }
            foreach (DeptUbah u in Menunggu(c))
            {
                if (u.Aksi == "baru" && u.Id != idUbah
                    && string.Equals(u.Nama, nama, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(u.Company, company, StringComparison.OrdinalIgnoreCase))
                {
                    return "Sudah ada department baru lokal dengan nama dan company yang sama.";
                }
            }
            string waktu = Waktu(DateTime.Now);
            if (idUbah > 0)
            {
                Jalan(c, null, "UPDATE department_ubah SET nama = @p0, company = @p1, induk = @p2, is_group = @p3, aktif = @p4, "
                    + "status = 'menunggu', pesan = '' WHERE id = @p5 AND aksi = 'baru'", nama, company, induk, isGroup, aktif, idUbah);
            }
            else
            {
                Jalan(c, null, "INSERT INTO department_ubah (aksi, kode, nama, company, induk, is_group, aktif, status, pesan, dibuat, oleh) "
                    + "VALUES ('baru', '', @p0, @p1, @p2, @p3, @p4, 'menunggu', '', @p5, @p6)",
                    nama, company, induk, isGroup, aktif, waktu, oleh ?? "");
            }
            return "";
        }

        // Mengubah induk dan/atau status aktif department yang sudah ada di HRIS. Nama dan Company tidak boleh diubah.
        public static string SimpanUbah(SQLiteConnection c, string kode, string induk, int aktif, string oleh)
        {
            Dictionary<string, DeptBaris> peta = PetaCermin(c);
            DeptBaris d;
            if (!peta.TryGetValue(kode ?? "", out d)) { return "Department tidak ada di salinan HRIS. Tarik dari HRIS dulu."; }
            induk = (induk ?? "").Trim();
            if (d.Induk.Length == 0) { induk = ""; }   // akar tetap akar
            else
            {
                if (induk.Length == 0) { return "Induk wajib dipilih."; }
                DeptBaris ind;
                if (!peta.TryGetValue(induk, out ind)) { return "Induk tidak ada di salinan HRIS."; }
                if (ind.IsGroup == 0) { return "Induk harus department berstatus Is Group."; }
                if (string.Equals(induk, d.Kode, StringComparison.OrdinalIgnoreCase)) { return "Induk tidak boleh department itu sendiri."; }
                string cur = induk;
                for (int langkah = 0; langkah < 100 && cur.Length > 0; langkah++)
                {
                    if (string.Equals(cur, d.Kode, StringComparison.OrdinalIgnoreCase)) { return "Induk tidak boleh turunan dari department itu sendiri."; }
                    DeptBaris nx;
                    if (!peta.TryGetValue(cur, out nx)) { break; }
                    cur = nx.Induk;
                }
            }
            Jalan(c, null, "DELETE FROM department_ubah WHERE aksi = 'ubah' AND kode = @p0 AND status IN ('menunggu', 'gagal')", d.Kode);
            if (string.Equals(induk, d.Induk, StringComparison.OrdinalIgnoreCase) && aktif == d.Aktif) { return ""; }
            Jalan(c, null, "INSERT INTO department_ubah (aksi, kode, nama, company, induk, is_group, aktif, status, pesan, dibuat, oleh) "
                + "VALUES ('ubah', @p0, @p1, @p2, @p3, @p4, @p5, 'menunggu', '', @p6, @p7)",
                d.Kode, d.Nama, d.Company, induk, d.IsGroup, aktif, Waktu(DateTime.Now), oleh ?? "");
            return "";
        }

        public static void Batalkan(SQLiteConnection c, long idUbah)
        {
            Jalan(c, null, "DELETE FROM department_ubah WHERE id = @p0 AND status IN ('menunggu', 'gagal')", idUbah);
        }

        public static void TandaiHasil(SQLiteConnection c, long id, bool ok, string pesan, DateTime sekarang)
        {
            if (ok) { Jalan(c, null, "UPDATE department_ubah SET status = 'terunggah', pesan = @p0, diunggah = @p1 WHERE id = @p2", pesan ?? "", Waktu(sekarang), id); }
            else { Jalan(c, null, "UPDATE department_ubah SET status = 'gagal', pesan = @p0 WHERE id = @p1", pesan ?? "", id); }
        }

        // Mengganti seluruh cermin HRIS (department_hris). Perubahan lokal tidak disentuh, kecuali yang
        // sudah sama dengan HRIS: itu dibersihkan. Mengembalikan jumlah perubahan lokal yang dibersihkan.
        public static int GantiCermin(SQLiteConnection c, List<DepartmentHrisBaris> daftar, DateTime sekarang)
        {
            if (daftar == null || daftar.Count == 0) { throw new InvalidOperationException("Server tidak mengirim satu pun department. Data lama tidak diubah."); }
            string waktu = Waktu(sekarang);
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                Jalan(c, t, "DELETE FROM department_hris");
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO department_hris (nama, induk, aktif, disalin, nama_tampil, company, is_group) "
                    + "VALUES (@a, @b, @c, @d, @e, @f, @g)", c, t))
                {
                    string[] kolom = new string[] { "@a", "@b", "@c", "@d", "@e", "@f", "@g" };
                    foreach (string n in kolom) { cmd.Parameters.Add(new SQLiteParameter(n)); }
                    foreach (DepartmentHrisBaris d in daftar)
                    {
                        object[] v = new object[] { d.Kode, d.Induk, d.Aktif, waktu, d.Nama, d.Company, d.IsGroup };
                        for (int i = 0; i < v.Length; i++) { cmd.Parameters[i].Value = v[i]; }
                        cmd.ExecuteNonQuery();
                    }
                }
                t.Commit();
            }
            return Bersihkan(c);
        }

        // Hapus perubahan lokal yang sudah sama dengan HRIS, atau yang department-nya sudah tidak ada.
        public static int Bersihkan(SQLiteConnection c)
        {
            List<DeptBaris> cermin = BacaCermin(c);
            Dictionary<string, DeptBaris> peta = new Dictionary<string, DeptBaris>(StringComparer.OrdinalIgnoreCase);
            foreach (DeptBaris d in cermin) { peta[d.Kode] = d; }
            int hapus = 0;
            foreach (DeptUbah u in Menunggu(c))
            {
                bool buang = false;
                if (u.Aksi == "ubah")
                {
                    DeptBaris d2;
                    if (!peta.TryGetValue(u.Kode, out d2)) { buang = true; }
                    else if (string.Equals(d2.Induk, u.Induk, StringComparison.OrdinalIgnoreCase) && d2.Aktif == u.Aktif) { buang = true; }
                }
                else
                {
                    foreach (DeptBaris d3 in cermin)
                    {
                        if (string.Equals(d3.Nama, u.Nama, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(d3.Company, u.Company, StringComparison.OrdinalIgnoreCase)) { buang = true; break; }
                    }
                }
                if (buang) { Jalan(c, null, "DELETE FROM department_ubah WHERE id = @p0", u.Id); hapus++; }
            }
            return hapus;
        }
    }
}