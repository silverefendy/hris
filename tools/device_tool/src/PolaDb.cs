using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Web.Script.Serialization;

namespace HrisDeviceTool.Data
{
    public class PolaBaris
    {
        public string Tanggal = "";
        public string Shift = "";
        public int Wajib;
        public int Works;
        public int Libur;
        public int Off;
        public string Sumber = "";
    }

    public class PolaItem
    {
        public string Nama = "";
        public int Jumlah;
        public List<PolaBaris> Baris = new List<PolaBaris>();
    }

    public class PolaHris
    {
        public DateTime Dari;
        public DateTime Sampai;
        public List<PolaItem> Pola = new List<PolaItem>();
        public List<KeyValuePair<string, string>> Tautan = new List<KeyValuePair<string, string>>();
        public List<AturanShift> Shift = new List<AturanShift>();
        public int Diproses;
        public List<string> Peringatan = new List<string>();
    }

    // Pola shift bersama dari HRIS: membaca balasan server dan menyimpannya ke database lokal.
    // Tidak menyentuh jaringan maupun mesin.
    public static class PolaDb
    {
        const string FmtTanggal = "yyyy-MM-dd";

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

        static DateTime Tanggal(string s)
        {
            DateTime d;
            if (!DateTime.TryParseExact(s, FmtTanggal, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                throw new FormatException("Tanggal dari server tidak dikenali: " + s);
            }
            return d;
        }

        public static PolaHris BacaRespons(string json)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            IDictionary<string, object> akar = Objek(js.DeserializeObject(json), "akar");
            IDictionary<string, object> m = Objek(Ambil(akar, "message"), "message");

            PolaHris h = new PolaHris();
            h.Dari = Tanggal(Teks(Ambil(m, "dari")));
            h.Sampai = Tanggal(Teks(Ambil(m, "sampai")));
            h.Diproses = Angka(Ambil(m, "diproses"));
            foreach (object p in Daftar(Ambil(m, "peringatan"), "peringatan")) { h.Peringatan.Add(Teks(p)); }

            List<string> kolom = new List<string>();
            foreach (object k in Daftar(Ambil(m, "kolom"), "kolom")) { kolom.Add(Teks(k)); }
            string[] perlu = new string[] { "tanggal", "shift", "wajib", "works", "libur", "off", "sumber" };
            int[] ix = new int[perlu.Length];
            for (int i = 0; i < perlu.Length; i++)
            {
                ix[i] = kolom.IndexOf(perlu[i]);
                if (ix[i] < 0) { throw new FormatException("Kolom \"" + perlu[i] + "\" tidak ada di balasan server."); }
            }

            HashSet<string> namaPola = new HashSet<string>(StringComparer.Ordinal);
            foreach (object po in Daftar(Ambil(m, "pola"), "pola"))
            {
                IDictionary<string, object> d = Objek(po, "isi pola");
                PolaItem it = new PolaItem();
                it.Nama = Teks(Ambil(d, "nama"));
                it.Jumlah = Angka(Ambil(d, "jumlah"));
                if (it.Nama.Length == 0) { throw new FormatException("Ada pola tanpa nama."); }
                if (!namaPola.Add(it.Nama)) { throw new FormatException("Nama pola ganda: " + it.Nama); }
                HashSet<string> tglPola = new HashSet<string>(StringComparer.Ordinal);
                foreach (object o in Daftar(Ambil(d, "baris"), "baris pola"))
                {
                    IList r = Daftar(o, "isi baris");
                    if (r.Count != kolom.Count) { throw new FormatException("Jumlah kolom pada satu baris pola tidak sama."); }
                    PolaBaris b = new PolaBaris();
                    b.Tanggal = Teks(r[ix[0]]);
                    b.Shift = Teks(r[ix[1]]);
                    b.Wajib = Angka(r[ix[2]]);
                    b.Works = Angka(r[ix[3]]);
                    b.Libur = Angka(r[ix[4]]);
                    b.Off = Angka(r[ix[5]]);
                    b.Sumber = Teks(r[ix[6]]);
                    DateTime t = Tanggal(b.Tanggal);
                    if (t < h.Dari || t > h.Sampai)
                    {
                        throw new FormatException("Baris pola di luar rentang: " + b.Tanggal);
                    }
                    if (!tglPola.Add(b.Tanggal)) { throw new FormatException("Tanggal ganda dalam satu pola: " + it.Nama + " " + b.Tanggal); }
                    it.Baris.Add(b);
                }
                h.Pola.Add(it);
            }

            Dictionary<string, int> hitung = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> idPakai = new HashSet<string>(StringComparer.Ordinal);
            foreach (object o in Daftar(Ambil(m, "tautan"), "tautan"))
            {
                IList r = Daftar(o, "isi tautan");
                if (r.Count != 2) { throw new FormatException("Satu tautan harus berisi ID dan nama pola."); }
                string id = Teks(r[0]);
                string nm = Teks(r[1]);
                if (id.Length == 0) { throw new FormatException("Ada tautan dengan ID kosong."); }
                if (!namaPola.Contains(nm)) { throw new FormatException("Tautan menunjuk pola yang tidak ada: " + nm); }
                if (!idPakai.Add(id)) { throw new FormatException("ID ganda di tautan: " + id); }
                int n;
                hitung.TryGetValue(nm, out n);
                hitung[nm] = n + 1;
                h.Tautan.Add(new KeyValuePair<string, string>(id, nm));
            }
            foreach (PolaItem it in h.Pola)
            {
                int n;
                hitung.TryGetValue(it.Nama, out n);
                if (n != it.Jumlah) { throw new FormatException("Jumlah tautan tidak cocok untuk pola " + it.Nama + "."); }
            }

            foreach (KeyValuePair<string, object> kv in Objek(Ambil(m, "shift"), "shift"))
            {
                IDictionary<string, object> d = Objek(kv.Value, kv.Key);
                AturanShift a = new AturanShift();
                a.Nama = kv.Key;
                a.Mulai = Teks(Ambil(d, "start_time"));
                a.Selesai = Teks(Ambil(d, "end_time"));
                a.LewatTengahMalam = Angka(Ambil(d, "crosses_midnight"));
                a.Durasi = Angka(Ambil(d, "duration_minutes"));
                a.Istirahat = Angka(Ambil(d, "break_minutes"));
                a.ToleransiTelat = Angka(Ambil(d, "late_tolerance_min"));
                a.ToleransiPulang = Angka(Ambil(d, "early_leave_tolerance_min"));
                a.JendelaSebelum = Angka(Ambil(d, "window_before_min"));
                a.BatasTelat = Angka(Ambil(d, "late_limit_min"));
                a.JendelaSesudah = Angka(Ambil(d, "window_after_min"));
                a.MinPulang = Angka(Ambil(d, "min_out_after_in_min"));
                a.LemburMin = Angka(Ambil(d, "overtime_min_minutes"));
                h.Shift.Add(a);
            }
            return h;
        }

        static void Jalan(SQLiteConnection c, SQLiteTransaction t, string sql, params object[] nilai)
        {
            using (SQLiteCommand cmd = new SQLiteCommand(sql, c, t))
            {
                for (int i = 0; i < nilai.Length; i++) { cmd.Parameters.AddWithValue("@p" + i, nilai[i]); }
                cmd.ExecuteNonQuery();
            }
        }

        // Mengganti seluruh pola lokal (satu rentang aktif) dan aturan shift. Satu transaksi.
        public static void Simpan(SQLiteConnection c, PolaHris h, DateTime sekarang)
        {
            if (h.Pola.Count == 0 || h.Tautan.Count == 0)
            {
                throw new InvalidOperationException("Server tidak mengirim pola atau tautan. Data lama tidak diubah.");
            }
            if (h.Shift.Count == 0)
            {
                throw new InvalidOperationException("Server tidak mengirim aturan shift. Data lama tidak diubah.");
            }
            string waktu = sekarang.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            string dari = h.Dari.ToString(FmtTanggal, CultureInfo.InvariantCulture);
            string sampai = h.Sampai.ToString(FmtTanggal, CultureInfo.InvariantCulture);
            int totalBaris = 0;
            using (SQLiteTransaction t = c.BeginTransaction())
            {
                Jalan(c, t, "DELETE FROM pola_shift");
                Jalan(c, t, "DELETE FROM jadwal_karyawan");
                using (SQLiteCommand cmd = new SQLiteCommand(
                    "INSERT INTO pola_shift (pola, tanggal, shift, wajib, works, libur, off, sumber) "
                    + "VALUES (@pola, @tgl, @shift, @wajib, @works, @libur, @off, @sumber)", c, t))
                {
                    string[] nama = new string[] { "@pola", "@tgl", "@shift", "@wajib", "@works", "@libur", "@off", "@sumber" };
                    foreach (string n in nama) { cmd.Parameters.Add(new SQLiteParameter(n)); }
                    foreach (PolaItem it in h.Pola)
                    {
                        foreach (PolaBaris b in it.Baris)
                        {
                            object[] v = new object[] { it.Nama, b.Tanggal, b.Shift, b.Wajib, b.Works, b.Libur, b.Off, b.Sumber };
                            for (int i = 0; i < v.Length; i++) { cmd.Parameters[i].Value = v[i]; }
                            cmd.ExecuteNonQuery();
                            totalBaris++;
                        }
                    }
                }
                using (SQLiteCommand cmd = new SQLiteCommand("INSERT INTO jadwal_karyawan (id_mesin, pola) VALUES (@id, @pola)", c, t))
                {
                    cmd.Parameters.Add(new SQLiteParameter("@id"));
                    cmd.Parameters.Add(new SQLiteParameter("@pola"));
                    foreach (KeyValuePair<string, string> kv in h.Tautan)
                    {
                        cmd.Parameters[0].Value = kv.Key;
                        cmd.Parameters[1].Value = kv.Value;
                        cmd.ExecuteNonQuery();
                    }
                }
                Jalan(c, t, "DELETE FROM aturan_shift");
                foreach (AturanShift a in h.Shift)
                {
                    Jalan(c, t, "INSERT INTO aturan_shift (nama, mulai, selesai, lewat_tengah_malam, durasi, istirahat, toleransi_telat, "
                        + "toleransi_pulang, jendela_sebelum, batas_telat, jendela_sesudah, min_pulang, lembur_min) "
                        + "VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12)",
                        a.Nama, a.Mulai, a.Selesai, a.LewatTengahMalam, a.Durasi, a.Istirahat, a.ToleransiTelat,
                        a.ToleransiPulang, a.JendelaSebelum, a.BatasTelat, a.JendelaSesudah, a.MinPulang, a.LemburMin);
                }
                Jalan(c, t, "INSERT INTO salin_pola (waktu, dari, sampai, pola, karyawan, baris, peringatan) VALUES (@p0, @p1, @p2, @p3, @p4, @p5, @p6)",
                    waktu, dari, sampai, h.Pola.Count, h.Tautan.Count, totalBaris, string.Join("; ", h.Peringatan.ToArray()));
                t.Commit();
            }
        }

        // True bila salinan pola terakhir ada isinya dan mencakup seluruh rentang [dari, sampai].
        public static bool Mencakup(SQLiteConnection c, DateTime dari, DateTime sampai)
        {
            string sd = null;
            string ss = null;
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT dari, sampai FROM salin_pola ORDER BY id DESC LIMIT 1", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                if (r.Read()) { sd = Convert.ToString(r[0], CultureInfo.InvariantCulture); ss = Convert.ToString(r[1], CultureInfo.InvariantCulture); }
            }
            if (sd == null || ss == null) { return false; }
            long n;
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT COUNT(*) FROM jadwal_karyawan", c))
            {
                n = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            if (n == 0) { return false; }
            string a = dari.ToString(FmtTanggal, CultureInfo.InvariantCulture);
            string b = sampai.ToString(FmtTanggal, CultureInfo.InvariantCulture);
            return string.CompareOrdinal(sd, a) <= 0 && string.CompareOrdinal(ss, b) >= 0;
        }
    }
}