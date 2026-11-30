using System;
using System.Collections.Generic;
using System.Globalization;

namespace HrisDeviceTool.Data
{
    public class HasilHari
    {
        public string Status = "";
        public string Shift = "";
        public bool AdaMasuk;
        public DateTime Masuk;
        public bool AdaPulang;
        public DateTime Pulang;
        public int Telat;
        public int PulangCepat;
        public int Lembur;
        public int JumlahTap;
        public string Catatan = "";
    }

    // Hitungan harian murni (tanpa database, tanpa jaringan). Meniru compute_day dan
    // calculate_working_hour di HRIS (services/working_hour.py), kecuali yang tidak diketahui
    // aplikasi: penolakan log (review_status), jam koreksi HRD, dan klasifikasi absen.
    // Satu tambahan khusus aplikasi: status "Belum selesai" bila jendela pulang belum lewat.
    public static class HitungHarian
    {
        public const int GerombolMenit = 10;
        public const int MarginLuarMenit = 180;
        public const string StatusBelum = "Belum selesai";

        static int MenitLantai(TimeSpan t)
        {
            return (int)Math.Floor(t.TotalSeconds / 60.0);
        }

        static DateTime LantaiMenit(DateTime d)
        {
            return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
        }

        static int Hitung(List<DateTime> tap, DateTime dari, DateTime sampai)
        {
            int n = 0;
            foreach (DateTime t in tap) { if (t >= dari && t <= sampai) { n++; } }
            return n;
        }

        static void CatatHariKosong(HasilHari h, List<DateTime> tap, DateTime hari)
        {
            int n = 0;
            DateTime akhir = hari.AddDays(1);
            foreach (DateTime t in tap) { if (t >= hari && t < akhir) { n++; } }
            h.JumlahTap = n;
            if (n > 0) { h.Catatan = "Ada " + n + " tap pada hari libur atau tanpa jadwal"; }
        }

        // aturan: aturan shift (null bila nama shift tidak ada di salinan). baris: jadwal (null bila tidak ada).
        // tap: semua tap satu ID, terurut naik, tanpa duplikat waktu. sekarang: waktu patokan hari berjalan.
        public static HasilHari Hari(AturanShift aturan, JadwalBaris baris, DateTime hari, List<DateTime> tap, DateTime sekarang)
        {
            HasilHari h = new HasilHari();
            hari = hari.Date;
            if (tap == null) { tap = new List<DateTime>(); }
            string nama = baris == null ? "" : baris.Shift;
            h.Shift = nama;

            if (baris == null || nama.Length == 0)
            {
                bool libur = baris != null && (baris.Off != 0 || baris.Libur != 0);
                h.Status = libur ? "Libur" : "Tidak Terjadwal";
                CatatHariKosong(h, tap, hari);
                return h;
            }
            if (aturan == null)
            {
                h.Status = "Tidak Terjadwal";
                h.Catatan = "Aturan shift \"" + nama + "\" tidak ada di salinan; salin shift dari HRIS lagi";
                return h;
            }
            if (baris.Works == 0)
            {
                h.Status = "Libur";
                CatatHariKosong(h, tap, hari);
                return h;
            }

            DateTime mulai = hari + TimeSpan.Parse(aturan.Mulai, CultureInfo.InvariantCulture);
            DateTime selesai = mulai.AddMinutes(aturan.Durasi);
            DateTime masukDari = mulai.AddMinutes(-aturan.JendelaSebelum);
            DateTime masukSampai = mulai.AddMinutes(aturan.BatasTelat);
            DateTime pulangSampai = selesai.AddMinutes(aturan.JendelaSesudah);

            List<DateTime> p = new List<DateTime>();
            foreach (DateTime t in tap) { if (t >= masukDari && t <= pulangSampai) { p.Add(t); } }

            int luar;
            TimeSpan satuDetik = TimeSpan.FromSeconds(1);
            if (aturan.LewatTengahMalam != 0)
            {
                TimeSpan margin = TimeSpan.FromMinutes(MarginLuarMenit);
                luar = 0;
                if (masukDari - margin < masukDari - satuDetik) { luar += Hitung(tap, masukDari - margin, masukDari - satuDetik); }
                if (pulangSampai + satuDetik < pulangSampai + margin) { luar += Hitung(tap, pulangSampai + satuDetik, pulangSampai + margin); }
            }
            else
            {
                luar = 0;
                if (hari < masukDari - satuDetik) { luar += Hitung(tap, hari, masukDari - satuDetik); }
                DateTime akhirHari = hari.AddDays(1) - satuDetik;
                if (pulangSampai + satuDetik < akhirHari) { luar += Hitung(tap, pulangSampai + satuDetik, akhirHari); }
            }

            if (p.Count == 0 && baris.Wajib == 0)
            {
                h.Status = "Libur";
                return h;
            }

            int iMasuk = -1;
            for (int i = 0; i < p.Count; i++)
            {
                if (p[i] >= masukDari && p[i] <= masukSampai) { iMasuk = i; break; }
            }
            int iPulang = -1;
            if (iMasuk >= 0)
            {
                DateTime paling = p[iMasuk].AddMinutes(aturan.MinPulang);
                for (int i = 0; i < p.Count; i++)
                {
                    if (i != iMasuk && p[i] >= paling && p[i] <= pulangSampai) { iPulang = i; }
                }
            }
            else
            {
                for (int i = 0; i < p.Count; i++)
                {
                    if (p[i] > masukSampai && p[i] <= pulangSampai) { iPulang = i; }
                }
            }

            h.JumlahTap = p.Count;
            h.AdaMasuk = iMasuk >= 0;
            h.AdaPulang = iPulang >= 0;
            if (h.AdaMasuk) { h.Masuk = p[iMasuk]; }
            if (h.AdaPulang) { h.Pulang = p[iPulang]; }

            if (h.AdaMasuk && h.AdaPulang) { h.Status = "Hadir"; }
            else if (h.AdaMasuk || h.AdaPulang) { h.Status = "Tidak Lengkap"; }
            else { h.Status = "Tidak Hadir"; }

            if (h.AdaMasuk)
            {
                int diff = MenitLantai(LantaiMenit(h.Masuk) - mulai);
                if (diff > aturan.ToleransiTelat) { h.Telat = diff; }
            }
            if (h.AdaPulang)
            {
                int diff = MenitLantai(selesai - LantaiMenit(h.Pulang));
                if (diff > aturan.ToleransiPulang) { h.PulangCepat = diff; }
                int lebih = MenitLantai(LantaiMenit(h.Pulang) - selesai);
                int langkah = aturan.LemburMin != 0 ? aturan.LemburMin : 1;
                if (h.Status == "Hadir" && lebih > 0 && lebih >= langkah)
                {
                    h.Lembur = (Math.Min(lebih, aturan.JendelaSesudah) / langkah) * langkah;
                }
            }

            List<string> alasan = new List<string>();
            if (h.Status == "Tidak Lengkap")
            {
                alasan.Add("Punch tidak lengkap (hanya " + (h.AdaMasuk ? "masuk" : "pulang") + ")");
            }
            List<DateTime> jangkar = new List<DateTime>();
            if (h.AdaMasuk) { jangkar.Add(h.Masuk); }
            if (h.AdaPulang) { jangkar.Add(h.Pulang); }
            int jauh = 0;
            for (int i = 0; i < p.Count; i++)
            {
                if (i == iMasuk || i == iPulang) { continue; }
                if (jangkar.Count > 0)
                {
                    int terdekat = int.MaxValue;
                    foreach (DateTime a in jangkar)
                    {
                        int d = Math.Abs(MenitLantai(p[i] - a));
                        if (d < terdekat) { terdekat = d; }
                    }
                    if (terdekat <= GerombolMenit) { continue; }
                }
                jauh++;
            }
            if (jauh > 0) { alasan.Add(jauh + " punch diabaikan di luar gerombolan " + GerombolMenit + " menit"); }
            if (luar > 0) { alasan.Add(luar + " punch di luar jendela hari kerja (dicatat, tidak dihitung)"); }

            // Khusus aplikasi: hari yang masih berjalan belum boleh dinilai Tidak Hadir / Tidak Lengkap.
            bool menunggu = h.Status == "Tidak Hadir" || (h.Status == "Tidak Lengkap" && h.AdaMasuk);
            if (menunggu && sekarang <= pulangSampai)
            {
                h.Status = StatusBelum;
                if (sekarang < masukDari) { alasan.Insert(0, "Hari belum dimulai"); }
                else if (!h.AdaMasuk && sekarang <= masukSampai) { alasan.Insert(0, "Menunggu tap masuk sampai " + masukSampai.ToString("dd-MM HH:mm", CultureInfo.InvariantCulture)); }
                else { alasan.Insert(0, "Jendela pulang masih berjalan sampai " + pulangSampai.ToString("dd-MM HH:mm", CultureInfo.InvariantCulture)); }
            }

            h.Catatan = string.Join("; ", alasan.ToArray());
            return h;
        }
    }
}
