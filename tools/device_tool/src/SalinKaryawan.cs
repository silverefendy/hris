using System;
using System.Data.SQLite;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Tombol "Salin dari HRIS" di tab Karyawan: mengambil karyawan Aktif dan department (hanya baca di server).
    public static class SalinKaryawan
    {
        const string JalurKaryawan = "/api/method/hris.hris_attendance.integrations.karyawan_api.get_karyawan";
        const string JalurDepartment = "/api/method/hris.hris_attendance.integrations.karyawan_api.get_department";
        const string Judul = "Salin karyawan dari HRIS";

        static string PesanGagal(int kode, string isi)
        {
            if (kode == 0) { return "Tidak dapat terhubung ke server: " + KirimHris.Potong(isi, 300); }
            if (kode == 401)
            {
                return "Token ditolak (HTTP 401). Periksa token dan saklar Agent Enabled di HRIS.\r\n"
                    + "Jangan diulang berkali-kali: 10 kegagalan dalam 10 menit memblokir IP ini sementara.";
            }
            Match m = Regex.Match(isi ?? "", "\"exception\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            string rinci = m.Success ? m.Groups[1].Value : isi;
            return "Server menolak permintaan (HTTP " + kode + "): " + KirimHris.Potong(rinci, 400)
                + "\r\n\r\nBila pesan menyebut karyawan_api tidak ditemukan: server perlu dimulai ulang agar berkas baru termuat.";
        }

        // true bila salinan berhasil disimpan.
        public static bool Jalankan(Form pemilik, Store st)
        {
            string url = (st.Data.UrlHris ?? "").Trim().TrimEnd('/');
            string token = HrisToken.Ambil(st);
            if (url.Length == 0 || token == null)
            {
                MessageBox.Show(pemilik, "Alamat server atau token belum ada di PC ini.\r\nIsi lewat Pengaturan > Koneksi HRIS (administrator).", Judul);
                return false;
            }
            if (MessageBox.Show(pemilik,
                "Salin daftar karyawan Aktif dan department dari HRIS ke PC ini?\r\n\r\n"
                + "Disalin: ID Finger, No Induk, nama, jabatan, department, grup.\r\n"
                + "Tidak disalin: KTP, NPWP, BPJS, rekening, tanggal lahir, alamat, gaji.\r\n\r\n"
                + "Salinan HRIS yang lama di PC ini diganti. Data dari mesin dan aplikasi lama tidak disentuh.",
                Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return false; }
            Cursor lama = pemilik.Cursor;
            try
            {
                pemilik.Cursor = Cursors.WaitCursor;
                KirimHris.SiapkanJaringan(url);
                int kode;
                string r1 = KirimHris.Post(url + JalurKaryawan, token, "{}", 120000, out kode);
                if (kode != 200)
                {
                    pemilik.Cursor = lama;
                    AuditLog.Tulis(Judul, "gagal (karyawan), HTTP " + kode);
                    MessageBox.Show(pemilik, PesanGagal(kode, r1), Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                int kode2;
                string r2 = KirimHris.Post(url + JalurDepartment, token, "{}", 120000, out kode2);
                if (kode2 != 200)
                {
                    pemilik.Cursor = lama;
                    AuditLog.Tulis(Judul, "gagal (department), HTTP " + kode2);
                    MessageBox.Show(pemilik, PesanGagal(kode2, r2), Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                SalinanHris h = new SalinanHris();
                KaryawanDb.BacaKaryawan(r1, h);
                KaryawanDb.BacaDepartment(r2, h);
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    KaryawanDb.Simpan(c, h, DateTime.Now);
                }
                int adaDept = 0, adaGrup = 0, adaInduk = 0;
                foreach (KaryawanHrisBaris b in h.Karyawan)
                {
                    if (b.Department.Length > 0) { adaDept++; }
                    if (b.Grup.Length > 0) { adaGrup++; }
                    if (b.NoInduk.Length > 0) { adaInduk++; }
                }
                string ringkas = h.Karyawan.Count + " karyawan, " + h.Department.Count + " department";
                AuditLog.Tulis(Judul, ringkas);
                StringBuilder sb = new StringBuilder("Selesai disimpan:\r\n" + ringkas);
                sb.Append("\r\n\r\nDepartment terisi: " + adaDept + " dari " + h.Karyawan.Count);
                sb.Append("\r\nGrup terisi: " + adaGrup);
                sb.Append("\r\nNo Induk terisi: " + adaInduk);
                foreach (string p in h.Peringatan) { sb.Append("\r\n\r\nPeringatan: " + p); }
                pemilik.Cursor = lama;
                MessageBox.Show(pemilik, sb.ToString(), Judul);
                return true;
            }
            catch (Exception ex)
            {
                pemilik.Cursor = lama;
                AuditLog.Tulis(Judul, "gagal: " + ex.Message);
                MessageBox.Show(pemilik, "Salin karyawan GAGAL: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally { pemilik.Cursor = lama; }
        }
    }
}