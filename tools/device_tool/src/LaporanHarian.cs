using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;

namespace HrisDeviceTool.Data
{
    public class BarisHarian
    {
        public string Id = "";
        public DateTime Tanggal;
        public HasilHari Hasil;
        public string MesinMasuk = "";
        public string MesinPulang = "";
    }

    // Laporan harian dari database lokal: jadwal shift (salinan HRIS) + log absensi. Hanya membaca.
    public static class LaporanHarian
    {
        const string FmtWaktu = "yyyy-MM-dd HH:mm:ss";
        const string FmtTgl = "yyyy-MM-dd";

        static int Angka(object o)
        {
            if (o == null || o is DBNull) { return 0; }
            return Convert.ToInt32(o, CultureInfo.InvariantCulture);
        }

        static string Teks(object o)
        {
            if (o == null || o is DBNull) { return ""; }
            return Convert.ToString(o, CultureInfo.InvariantCulture).Trim();
        }

        // Salinan logika PolaDb.Mencakup supaya berkas ini tidak bergantung pada PolaDb.
        static bool PolaMencakup(SQLiteConnection c, DateTime dari, DateTime sampai)
        {
            try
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
                return string.CompareOrdinal(sd, dari.ToString(FmtTgl, CultureInfo.InvariantCulture)) <= 0
                    && string.CompareOrdinal(ss, sampai.ToString(FmtTgl, CultureInfo.InvariantCulture)) >= 0;
            }
            catch (SQLiteException) { return false; }
        }

        public static long JumlahJadwal(SQLiteConnection c, DateTime dari, DateTime sampai)
        {
            return JumlahJadwal(c, dari, sampai, true);
        }

        public static long JumlahJadwal(SQLiteConnection c, DateTime dari, DateTime sampai, bool izinkanPola)
        {
            string sqlJumlah = (izinkanPola && PolaMencakup(c, dari, sampai))
                ? "SELECT COUNT(*) FROM jadwal_karyawan k JOIN pola_shift p ON p.pola = k.pola WHERE p.tanggal >= @a AND p.tanggal <= @b"
                : "SELECT COUNT(*) FROM jadwal_shift WHERE tanggal >= @a AND tanggal <= @b";
            using (SQLiteCommand cmd = new SQLiteCommand(sqlJumlah, c))
            {
                cmd.Parameters.AddWithValue("@a", dari.ToString(FmtTgl, CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@b", sampai.ToString(FmtTgl, CultureInfo.InvariantCulture));
                return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        static Dictionary<string, AturanShift> BacaAturan(SQLiteConnection c)
        {
            Dictionary<string, AturanShift> d = new Dictionary<string, AturanShift>(StringComparer.Ordinal);
            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT nama, mulai, selesai, lewat_tengah_malam, durasi, istirahat, toleransi_telat, toleransi_pulang, " +
                "jendela_sebelum, batas_telat, jendela_sesudah, min_pulang, lembur_min FROM aturan_shift", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    AturanShift a = new AturanShift();
                    a.Nama = Teks(r[0]);
                    a.Mulai = Teks(r[1]);
                    a.Selesai = Teks(r[2]);
                    a.LewatTengahMalam = Angka(r[3]);
                    a.Durasi = Angka(r[4]);
                    a.Istirahat = Angka(r[5]);
                    a.ToleransiTelat = Angka(r[6]);
                    a.ToleransiPulang = Angka(r[7]);
                    a.JendelaSebelum = Angka(r[8]);
                    a.BatasTelat = Angka(r[9]);
                    a.JendelaSesudah = Angka(r[10]);
                    a.MinPulang = Angka(r[11]);
                    a.LemburMin = Angka(r[12]);
                    d[a.Nama] = a;
                }
            }
            return d;
        }

        public static List<BarisHarian> Muat(SQLiteConnection c, DateTime dari, DateTime sampai, DateTime sekarang)
        {
            return Muat(c, dari, sampai, sekarang, null);
        }

        // Semua baris jadwal pada rentang [dari, sampai] (tanggal, inklusif), lengkap dengan hasil hitungan.
        // mesin: null = semua mesin; bila diisi, HANYA tap dari mesin itu yang dihitung.
        public static List<BarisHarian> Muat(SQLiteConnection c, DateTime dari, DateTime sampai, DateTime sekarang, string mesin)
        {
            return Muat(c, dari, sampai, sekarang, mesin, true);
        }

        // izinkanPola = false memaksa jalur lama (jadwal_shift); dipakai uji perbandingan.
        public static List<BarisHarian> Muat(SQLiteConnection c, DateTime dari, DateTime sampai, DateTime sekarang, string mesin, bool izinkanPola)
        {
            dari = dari.Date;
            sampai = sampai.Date;
            Dictionary<string, AturanShift> aturan = BacaAturan(c);

            bool lewatPola = izinkanPola && PolaMencakup(c, dari, sampai);
            List<JadwalBaris> jadwal = new List<JadwalBaris>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            using (SQLiteCommand cmd = new SQLiteCommand(
                (lewatPola ? "SELECT k.id_mesin, p.tanggal, p.shift, p.wajib, p.works, p.libur, p.off, p.sumber FROM jadwal_karyawan k JOIN pola_shift p ON p.pola = k.pola " : "SELECT id_mesin, tanggal, shift, wajib, works, libur, off, sumber FROM jadwal_shift ") +
                (lewatPola ? "WHERE p.tanggal >= @a AND p.tanggal <= @b ORDER BY p.tanggal, k.id_mesin" : "WHERE tanggal >= @a AND tanggal <= @b ORDER BY tanggal, id_mesin"), c))
            {
                cmd.Parameters.AddWithValue("@a", dari.ToString(FmtTgl, CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@b", sampai.ToString(FmtTgl, CultureInfo.InvariantCulture));
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        JadwalBaris b = new JadwalBaris();
                        b.Id = Teks(r[0]);
                        b.Tanggal = Teks(r[1]);
                        b.Shift = Teks(r[2]);
                        b.Wajib = Angka(r[3]);
                        b.Works = Angka(r[4]);
                        b.Libur = Angka(r[5]);
                        b.Off = Angka(r[6]);
                        b.Sumber = Teks(r[7]);
                        jadwal.Add(b);
                        ids.Add(b.Id);
                    }
                }
            }

            // Tap: satu hari sebelum dan dua hari sesudah rentang (shift lewat tengah malam + jendela sesudah).
            // Tap yang sama di dua mesin dihitung satu; nama mesinnya digabung untuk kolom Mesin.
            Dictionary<string, List<DateTime>> tap = new Dictionary<string, List<DateTime>>(StringComparer.Ordinal);
            Dictionary<string, string> asal = new Dictionary<string, string>(StringComparer.Ordinal);
            bool satuMesin = mesin != null && mesin.Length > 0;
            using (SQLiteCommand cmd = new SQLiteCommand(
                "SELECT id_mesin, waktu, GROUP_CONCAT(DISTINCT mesin) FROM log_absensi WHERE waktu >= @a AND waktu < @b" +
                (satuMesin ? " AND mesin = @m" : "") + " GROUP BY id_mesin, waktu ORDER BY id_mesin, waktu", c))
            {
                cmd.Parameters.AddWithValue("@a", dari.AddDays(-1).ToString(FmtWaktu, CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("@b", sampai.AddDays(3).ToString(FmtWaktu, CultureInfo.InvariantCulture));
                if (satuMesin) { cmd.Parameters.AddWithValue("@m", mesin); }
                using (SQLiteDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string id = Teks(r[0]);
                        if (!ids.Contains(id)) { continue; }
                        string ws = Teks(r[1]);
                        DateTime w;
                        if (!DateTime.TryParseExact(ws, FmtWaktu, CultureInfo.InvariantCulture, DateTimeStyles.None, out w)) { continue; }
                        List<DateTime> daftar;
                        if (!tap.TryGetValue(id, out daftar)) { daftar = new List<DateTime>(); tap[id] = daftar; }
                        daftar.Add(w);
                        asal[id + "|" + ws] = Teks(r[2]).Replace(",", ", ");
                    }
                }
            }

            List<DateTime> kosong = new List<DateTime>();
            List<BarisHarian> hasil = new List<BarisHarian>();
            foreach (JadwalBaris b in jadwal)
            {
                DateTime tgl;
                if (!DateTime.TryParseExact(b.Tanggal, FmtTgl, CultureInfo.InvariantCulture, DateTimeStyles.None, out tgl)) { continue; }
                AturanShift a;
                if (b.Shift.Length == 0 || !aturan.TryGetValue(b.Shift, out a)) { a = null; }
                List<DateTime> t;
                if (!tap.TryGetValue(b.Id, out t)) { t = kosong; }
                BarisHarian x = new BarisHarian();
                x.Id = b.Id;
                x.Tanggal = tgl;
                x.Hasil = HitungHarian.Hari(a, b, tgl, t, sekarang);
                string nm;
                if (x.Hasil.AdaMasuk && asal.TryGetValue(b.Id + "|" + x.Hasil.Masuk.ToString(FmtWaktu, CultureInfo.InvariantCulture), out nm)) { x.MesinMasuk = nm; }
                if (x.Hasil.AdaPulang && asal.TryGetValue(b.Id + "|" + x.Hasil.Pulang.ToString(FmtWaktu, CultureInfo.InvariantCulture), out nm)) { x.MesinPulang = nm; }
                hasil.Add(x);
            }
            return hasil;
        }
    }
}
