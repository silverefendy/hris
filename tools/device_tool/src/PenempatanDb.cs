using System;
using System.Collections.Generic;
using System.Data.SQLite;

namespace HrisDeviceTool.Data
{
    public class PenempatanAturan
    {
        public long Id;
        public string Tipe = "";
        public string Nilai = "";
        public string Mesin = "";
        public bool SubIkut;
        public bool Aktif;
        public string Dibuat = "";
        public string Oleh = "";
        public string Tindakan = "kirim";
    }

    public class PenempatanHasil
    {
        public Dictionary<string, List<string>> PerId = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> PerIdHapus = new Dictionary<string, List<string>>();
        public HashSet<string> Konflik = new HashSet<string>();
        public Dictionary<string, string> NamaId = new Dictionary<string, string>();
        public Dictionary<string, string> DeptId = new Dictionary<string, string>();
        public Dictionary<string, int> PerMesin = new Dictionary<string, int>();
        public int TanpaDepartment;
        public int AturanAktif;
        public int AturanIdTidakAda;
        public int AturanMesinTidakAda;
    }

    public class PenempatanDiagnosa
    {
        public int TotalUser;
        public int TanpaDepartment;
        public List<string> DepartmentTidakDikenal = new List<string>();
    }

    // Aturan penempatan user ke mesin. Hanya menyentuh database lokal, tidak menyentuh mesin.
    // Aturan disimpan; hasil per ID dihitung dari aturan (tidak disimpan).
    public static class PenempatanDb
    {
        public const string TipeDepartment = "department";
        public const string TipeOrang = "orang";
        public const string TipeKecuali = "kecuali";
        public const string Semua = "*";
        public const string TindakanKirim = "kirim";
        public const string TindakanHapus = "hapus";

        sealed class UserRow
        {
            public string Id = "";
            public string Nama = "";
            public string Dept = "";
        }

        sealed class Pohon
        {
            public Dictionary<string, List<string>> Anak = new Dictionary<string, List<string>>();
            public HashSet<string> Nama = new HashSet<string>();
        }

        static string Teks(object o)
        {
            if (o == null || o == DBNull.Value) { return ""; }
            return Convert.ToString(o).Trim();
        }

        static object Nilai(string s)
        {
            if (string.IsNullOrEmpty(s)) { return DBNull.Value; }
            return s;
        }

        static string Kecil(string s)
        {
            return (s ?? "").Trim().ToLowerInvariant();
        }

        static string Rapi(string s)
        {
            if (s == null) { return ""; }
            return string.Join(" ", s.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        static List<UserRow> BacaUser(SQLiteConnection c, bool termasukNonaktif = false)
        {
            List<UserRow> hasil = new List<UserRow>();
            string sql = "SELECT m.id_mesin, m.nama_mesin, COALESCE(NULLIF(TRIM(m.department), ''), k.department) FROM user_master m LEFT JOIN karyawan_hris k ON k.dokumen = m.dokumen_hris" + (termasukNonaktif ? "" : " WHERE m.status <> 'nonaktif'") + " ORDER BY m.id_mesin";
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    UserRow u = new UserRow();
                    u.Id = Teks(r.GetValue(0));
                    u.Nama = Teks(r.GetValue(1));
                    u.Dept = Teks(r.GetValue(2));
                    hasil.Add(u);
                }
            }
            return hasil;
        }

        // ID yang disebut aturan hapus tetapi tidak ada di master: ambil dari snapshot mesin.
        static void TambahIdMesin(SQLiteConnection c, Dictionary<string, UserRow> perId)
        {
            foreach (PenempatanAturan a in Daftar(c))
            {
                if (!a.Aktif || a.Tindakan != TindakanHapus || a.Tipe != TipeOrang) { continue; }
                if (a.Nilai == Semua || perId.ContainsKey(a.Nilai)) { continue; }
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama FROM user_mesin WHERE id_mesin = @i LIMIT 1", c))
                {
                    cmd.Parameters.AddWithValue("@i", a.Nilai);
                    object v = cmd.ExecuteScalar();
                    if (v == null) { continue; }
                    UserRow u = new UserRow();
                    u.Id = a.Nilai;
                    u.Nama = v == DBNull.Value ? "" : Teks(v);
                    u.Dept = "";
                    perId[u.Id] = u;
                }
            }
        }

        static Pohon BacaPohon(SQLiteConnection c)
        {
            Pohon p = new Pohon();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama, induk FROM department_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string n = Kecil(Teks(r.GetValue(0)));
                    string ind = Kecil(Teks(r.GetValue(1)));
                    if (n.Length == 0) { continue; }
                    p.Nama.Add(n);
                    if (ind.Length > 0)
                    {
                        List<string> l;
                        if (!p.Anak.TryGetValue(ind, out l)) { l = new List<string>(); p.Anak[ind] = l; }
                        l.Add(n);
                    }
                }
            }
            return p;
        }

        // Department itu sendiri ditambah semua turunannya. Aman terhadap siklus.
        static HashSet<string> Turunan(Pohon p, string nama)
        {
            HashSet<string> lihat = new HashSet<string>();
            Queue<string> antre = new Queue<string>();
            string awal = Kecil(nama);
            lihat.Add(awal);
            antre.Enqueue(awal);
            while (antre.Count > 0)
            {
                string x = antre.Dequeue();
                List<string> anak;
                if (p.Anak.TryGetValue(x, out anak))
                {
                    foreach (string a in anak)
                    {
                        if (lihat.Add(a)) { antre.Enqueue(a); }
                    }
                }
            }
            return lihat;
        }

        static PenempatanAturan Isi(SQLiteDataReader r)
        {
            PenempatanAturan a = new PenempatanAturan();
            a.Id = Convert.ToInt64(r.GetValue(0));
            a.Tipe = Teks(r.GetValue(1));
            a.Nilai = Teks(r.GetValue(2));
            a.Mesin = Teks(r.GetValue(3));
            a.SubIkut = Convert.ToInt64(r.GetValue(4)) != 0;
            a.Aktif = Convert.ToInt64(r.GetValue(5)) != 0;
            a.Dibuat = Teks(r.GetValue(6));
            a.Oleh = Teks(r.GetValue(7));
            a.Tindakan = Teks(r.GetValue(8)) == TindakanHapus ? TindakanHapus : TindakanKirim;
            return a;
        }

        const string KolomAturan = "id, tipe, nilai, mesin, sub_ikut, aktif, dibuat, oleh, tindakan";

        public static List<PenempatanAturan> Daftar(SQLiteConnection c)
        {
            List<PenempatanAturan> hasil = new List<PenempatanAturan>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT " + KolomAturan + " FROM penempatan_aturan ORDER BY id", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { hasil.Add(Isi(r)); }
            }
            return hasil;
        }

        static PenempatanAturan BacaSatu(SQLiteConnection c, SQLiteTransaction t, long id)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT " + KolomAturan + " FROM penempatan_aturan WHERE id = @i", c, t))
            {
                cmd.Parameters.AddWithValue("@i", id);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read()) { return Isi(r); }
                }
            }
            return null;
        }

        public static string Uraian(PenempatanAturan a)
        {
            string s = a.Tipe + " " + a.Nilai + " -> " + a.Mesin;
            if (a.Tindakan == TindakanHapus) { s = "[hapus] " + s; }
            if (a.Tipe == TipeDepartment) { s += a.SubIkut ? " (+sub-department)" : " (tanpa sub-department)"; }
            if (!a.Aktif) { s += " [nonaktif]"; }
            return s;
        }

        static void Catat(SQLiteConnection c, SQLiteTransaction t, string pengguna, string peran, string idKunci, string lama, string baru, string catatan)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO master_log (waktu, pengguna, peran, id_mesin, kolom, nilai_lama, nilai_baru, catatan) VALUES (@w, @u, @p, @i, 'penempatan', @l, @b, @c)", c, t))
            {
                cmd.Parameters.AddWithValue("@w", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@u", Nilai(pengguna));
                cmd.Parameters.AddWithValue("@p", Nilai(peran));
                cmd.Parameters.AddWithValue("@i", idKunci);
                cmd.Parameters.AddWithValue("@l", Nilai(lama));
                cmd.Parameters.AddWithValue("@b", Nilai(baru));
                cmd.Parameters.AddWithValue("@c", Nilai(catatan));
                cmd.ExecuteNonQuery();
            }
        }

        static string IdKunci(PenempatanAturan a)
        {
            if (a.Tipe == TipeDepartment) { return "dept:" + a.Nilai; }
            return a.Nilai;
        }

        static string NamaMesin(SQLiteConnection c, string input)
        {
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama FROM mesin WHERE lower(nama) = lower(@n)", c))
            {
                cmd.Parameters.AddWithValue("@n", input);
                object o = cmd.ExecuteScalar();
                if (o == null || o == DBNull.Value) { return null; }
                return Convert.ToString(o);
            }
        }

        // Mengembalikan "" bila berhasil, atau pesan alasan penolakan.
        public static string Tambah(SQLiteConnection c, string tipe, string nilai, string mesin, bool subIkut, string pengguna, string peran, string tindakan = TindakanKirim)
        {
            tipe = Kecil(tipe);
            nilai = Rapi(nilai);
            mesin = Rapi(mesin);
            if (tipe != TipeDepartment && tipe != TipeOrang && tipe != TipeKecuali) { return "Tipe aturan tidak dikenal."; }
            tindakan = Kecil(tindakan);
            if (tindakan != TindakanKirim && tindakan != TindakanHapus) { return "Tindakan tidak dikenal."; }
            if (nilai.Length == 0) { return "Nilai aturan kosong."; }
            if (mesin.Length == 0) { return "Mesin kosong."; }
            if (tipe == TipeKecuali && nilai == Semua) { return "Pengecualian harus untuk satu ID."; }
            string mesinSimpan = Semua;
            if (mesin != Semua)
            {
                mesinSimpan = NamaMesin(c, mesin);
                if (mesinSimpan == null) { return "Mesin tidak ada di database lokal: " + mesin; }
            }
            if (tipe == TipeDepartment)
            {
                Pohon p = BacaPohon(c);
                if (!p.Nama.Contains(Kecil(nilai))) { return "Department tidak ada di database lokal: " + nilai; }
            }
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                using (SQLiteCommand cek = new SQLiteCommand("SELECT COUNT(*) FROM penempatan_aturan WHERE tipe = @t AND lower(nilai) = lower(@n) AND mesin = @m AND tindakan = @k", c, t))
                {
                    cek.Parameters.AddWithValue("@t", tipe);
                    cek.Parameters.AddWithValue("@n", nilai);
                    cek.Parameters.AddWithValue("@m", mesinSimpan);
                    cek.Parameters.AddWithValue("@k", tindakan);
                    if (Convert.ToInt64(cek.ExecuteScalar()) > 0) { return "Aturan yang sama sudah ada."; }
                }
                long id;
                using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO penempatan_aturan (tipe, nilai, mesin, sub_ikut, aktif, dibuat, oleh, tindakan) VALUES (@t, @n, @m, @s, 1, @d, @o, @k)", c, t))
                {
                    cmd.Parameters.AddWithValue("@t", tipe);
                    cmd.Parameters.AddWithValue("@n", nilai);
                    cmd.Parameters.AddWithValue("@m", mesinSimpan);
                    cmd.Parameters.AddWithValue("@s", subIkut ? 1 : 0);
                    cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("@o", Nilai(pengguna));
                    cmd.Parameters.AddWithValue("@k", tindakan);
                    cmd.ExecuteNonQuery();
                }
                using (SQLiteCommand cmd2 = new SQLiteCommand("SELECT last_insert_rowid()", c, t)) { id = Convert.ToInt64(cmd2.ExecuteScalar()); }
                PenempatanAturan baru = BacaSatu(c, t, id);
                Catat(c, t, pengguna, peran, IdKunci(baru), null, Uraian(baru), "tambah aturan #" + id);
                t.Commit();
            }
            return "";
        }

        public static string Hapus(SQLiteConnection c, long id, string pengguna, string peran)
        {
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                PenempatanAturan a = BacaSatu(c, t, id);
                if (a == null) { return "Aturan tidak ditemukan."; }
                using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM penempatan_aturan WHERE id = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.ExecuteNonQuery();
                }
                Catat(c, t, pengguna, peran, IdKunci(a), Uraian(a), null, "hapus aturan #" + id);
                t.Commit();
            }
            return "";
        }

        public static string SetAktif(SQLiteConnection c, long id, bool aktif, string pengguna, string peran)
        {
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                PenempatanAturan a = BacaSatu(c, t, id);
                if (a == null) { return "Aturan tidak ditemukan."; }
                if (a.Aktif == aktif) { return ""; }
                string lama = Uraian(a);
                using (SQLiteCommand cmd = new SQLiteCommand("UPDATE penempatan_aturan SET aktif = @a WHERE id = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@a", aktif ? 1 : 0);
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.ExecuteNonQuery();
                }
                a.Aktif = aktif;
                Catat(c, t, pengguna, peran, IdKunci(a), lama, Uraian(a), (aktif ? "aktifkan" : "nonaktifkan") + " aturan #" + id);
                t.Commit();
            }
            return "";
        }

        public static string SetTindakan(SQLiteConnection c, long id, string tindakan, string pengguna, string peran)
        {
            tindakan = Kecil(tindakan);
            if (tindakan != TindakanKirim && tindakan != TindakanHapus) { return "Tindakan tidak dikenal."; }
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                PenempatanAturan a = BacaSatu(c, t, id);
                if (a == null) { return "Aturan tidak ditemukan."; }
                if (a.Tindakan == tindakan) { return ""; }
                using (SQLiteCommand cek = new SQLiteCommand("SELECT COUNT(*) FROM penempatan_aturan WHERE tipe = @t AND lower(nilai) = lower(@n) AND mesin = @m AND tindakan = @k", c, t))
                {
                    cek.Parameters.AddWithValue("@t", a.Tipe);
                    cek.Parameters.AddWithValue("@n", a.Nilai);
                    cek.Parameters.AddWithValue("@m", a.Mesin);
                    cek.Parameters.AddWithValue("@k", tindakan);
                    if (Convert.ToInt64(cek.ExecuteScalar()) > 0) { return "Aturan yang sama sudah ada."; }
                }
                string lama = Uraian(a);
                using (SQLiteCommand cmd = new SQLiteCommand("UPDATE penempatan_aturan SET tindakan = @k WHERE id = @i", c, t))
                {
                    cmd.Parameters.AddWithValue("@k", tindakan);
                    cmd.Parameters.AddWithValue("@i", id);
                    cmd.ExecuteNonQuery();
                }
                a.Tindakan = tindakan;
                Catat(c, t, pengguna, peran, IdKunci(a), lama, Uraian(a), "ganti tindakan aturan #" + id);
                t.Commit();
            }
            return "";
        }

        static List<string> Tujuan(string mesin, List<string> semua, Dictionary<string, string> kanon, PenempatanHasil h)
        {
            List<string> hasil = new List<string>();
            if (mesin == Semua) { hasil.AddRange(semua); return hasil; }
            string kn;
            if (kanon.TryGetValue(Kecil(mesin), out kn)) { hasil.Add(kn); } else { h.AturanMesinTidakAda++; }
            return hasil;
        }

        static void Beri(Dictionary<string, HashSet<string>> inc, string id, string mesin)
        {
            HashSet<string> s;
            if (!inc.TryGetValue(id, out s)) { s = new HashSet<string>(); inc[id] = s; }
            s.Add(mesin);
        }

        // Menghitung ID mana masuk mesin mana dari aturan aktif. Hanya membaca database.
        public static Dictionary<string, string> NamaSemuaId(SQLiteConnection c)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (UserRow u in BacaUser(c)) { d[u.Id] = u.Nama; }
            return d;
        }

        public static List<string[]> DaftarBelumMasuk(SQLiteConnection c, PenempatanHasil h)
        {
            List<string[]> l = new List<string[]>();
            foreach (UserRow u in BacaUser(c))
            {
                if (h.PerId.ContainsKey(u.Id) || h.PerIdHapus.ContainsKey(u.Id)) { continue; }
                l.Add(new string[] { u.Id, u.Nama, u.Dept });
            }
            l.Sort(delegate (string[] a, string[] b)
            {
                long x;
                long y;
                if (long.TryParse(a[0], out x) && long.TryParse(b[0], out y)) { return x.CompareTo(y); }
                return string.CompareOrdinal(a[0], b[0]);
            });
            return l;
        }

        public static PenempatanHasil Hitung(SQLiteConnection c)
        {
            PenempatanHasil h = HitungSatu(c, TindakanKirim);
            PenempatanHasil x = HitungSatu(c, TindakanHapus);
            h.PerIdHapus = x.PerId;
            h.AturanAktif += x.AturanAktif;
            h.AturanIdTidakAda += x.AturanIdTidakAda;
            h.AturanMesinTidakAda += x.AturanMesinTidakAda;
            foreach (string id in new List<string>(h.PerIdHapus.Keys))
            {
                List<string> kirim;
                if (!h.PerId.TryGetValue(id, out kirim)) { continue; }
                List<string> hapus = h.PerIdHapus[id];
                foreach (string m in new List<string>(hapus))
                {
                    if (!kirim.Contains(m)) { continue; }
                    h.Konflik.Add(id + "\u0001" + m.ToLowerInvariant());
                    kirim.Remove(m);
                    hapus.Remove(m);
                    h.PerMesin[m] = h.PerMesin[m] - 1;
                }
                if (kirim.Count == 0) { h.PerId.Remove(id); h.NamaId.Remove(id); h.DeptId.Remove(id); }
                if (hapus.Count == 0) { h.PerIdHapus.Remove(id); }
            }
            foreach (string id in h.PerIdHapus.Keys)
            {
                string v;
                if (x.NamaId.TryGetValue(id, out v)) { h.NamaId[id] = v; }
                if (x.DeptId.TryGetValue(id, out v)) { h.DeptId[id] = v; }
            }
            return h;
        }

        static PenempatanHasil HitungSatu(SQLiteConnection c, string tindakan)
        {
            PenempatanHasil h = new PenempatanHasil();
            List<string> semuaMesin = new List<string>();
            Dictionary<string, string> kanon = new Dictionary<string, string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama FROM mesin ORDER BY nama", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string n = Teks(r.GetValue(0));
                    if (n.Length == 0) { continue; }
                    semuaMesin.Add(n);
                    kanon[Kecil(n)] = n;
                }
            }
            List<UserRow> users = BacaUser(c, tindakan == TindakanHapus);
            if (tindakan == TindakanKirim)
            {
                // Karyawan yang diarsipkan tidak ikut dikirim ke mesin.
                HashSet<string> arsip = ArsipDb.Daftar(c);
                users.RemoveAll(delegate (UserRow u) { return arsip.Contains(u.Id); });
            }
            Dictionary<string, UserRow> perId = new Dictionary<string, UserRow>();
            Dictionary<string, List<string>> perDept = new Dictionary<string, List<string>>();
            foreach (UserRow u in users)
            {
                perId[u.Id] = u;
                if (u.Dept.Length == 0) { h.TanpaDepartment++; continue; }
                string kd = Kecil(u.Dept);
                List<string> l;
                if (!perDept.TryGetValue(kd, out l)) { l = new List<string>(); perDept[kd] = l; }
                l.Add(u.Id);
            }
            if (tindakan == TindakanHapus) { TambahIdMesin(c, perId); }
            Pohon pohon = BacaPohon(c);
            Dictionary<string, HashSet<string>> inc = new Dictionary<string, HashSet<string>>();
            HashSet<string> kecuali = new HashSet<string>();
            foreach (PenempatanAturan a in Daftar(c))
            {
                if (!a.Aktif || a.Tindakan != tindakan) { continue; }
                h.AturanAktif++;
                List<string> tujuan = Tujuan(a.Mesin, semuaMesin, kanon, h);
                if (tujuan.Count == 0) { continue; }
                if (a.Tipe == TipeDepartment)
                {
                    HashSet<string> deptSet;
                    if (a.SubIkut) { deptSet = Turunan(pohon, a.Nilai); } else { deptSet = new HashSet<string>(); deptSet.Add(Kecil(a.Nilai)); }
                    foreach (string kd in deptSet)
                    {
                        List<string> daftar;
                        if (!perDept.TryGetValue(kd, out daftar)) { continue; }
                        foreach (string id in daftar)
                        {
                            foreach (string m in tujuan) { Beri(inc, id, m); }
                        }
                    }
                }
                else if (a.Tipe == TipeOrang)
                {
                    if (a.Nilai == Semua)
                    {
                        foreach (UserRow u in users)
                        {
                            foreach (string m in tujuan) { Beri(inc, u.Id, m); }
                        }
                    }
                    else if (perId.ContainsKey(a.Nilai))
                    {
                        foreach (string m in tujuan) { Beri(inc, a.Nilai, m); }
                    }
                    else { h.AturanIdTidakAda++; }
                }
                else if (a.Tipe == TipeKecuali)
                {
                    if (perId.ContainsKey(a.Nilai))
                    {
                        foreach (string m in tujuan) { kecuali.Add(a.Nilai + "\u0001" + m); }
                    }
                    else { h.AturanIdTidakAda++; }
                }
            }
            foreach (KeyValuePair<string, HashSet<string>> kv in inc)
            {
                List<string> daftarMesin = new List<string>();
                foreach (string m in kv.Value)
                {
                    if (!kecuali.Contains(kv.Key + "\u0001" + m)) { daftarMesin.Add(m); }
                }
                if (daftarMesin.Count == 0) { continue; }
                daftarMesin.Sort(StringComparer.Ordinal);
                h.PerId[kv.Key] = daftarMesin;
                UserRow ur = perId[kv.Key];
                h.NamaId[kv.Key] = ur.Nama;
                h.DeptId[kv.Key] = ur.Dept;
                foreach (string m in daftarMesin)
                {
                    int n;
                    h.PerMesin.TryGetValue(m, out n);
                    h.PerMesin[m] = n + 1;
                }
            }
            return h;
        }

        // Memeriksa isi department user terhadap pohon department lokal.
        public static PenempatanDiagnosa Diagnosa(SQLiteConnection c)
        {
            PenempatanDiagnosa d = new PenempatanDiagnosa();
            List<UserRow> users = BacaUser(c);
            Pohon pohon = BacaPohon(c);
            Dictionary<string, int> asing = new Dictionary<string, int>();
            foreach (UserRow u in users)
            {
                d.TotalUser++;
                if (u.Dept.Length == 0) { d.TanpaDepartment++; continue; }
                if (!pohon.Nama.Contains(Kecil(u.Dept)))
                {
                    int n;
                    asing.TryGetValue(u.Dept, out n);
                    asing[u.Dept] = n + 1;
                }
            }
            List<KeyValuePair<string, int>> urut = new List<KeyValuePair<string, int>>(asing);
            urut.Sort(delegate (KeyValuePair<string, int> x, KeyValuePair<string, int> y) { return y.Value.CompareTo(x.Value); });
            for (int i = 0; i < urut.Count && i < 20; i++) { d.DepartmentTidakDikenal.Add(urut[i].Key + " (" + urut[i].Value + ")"); }
            return d;
        }
    }
}