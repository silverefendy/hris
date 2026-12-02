using System;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Mengambil angka ID terbesar dari server HRIS (hanya membaca; server tidak memesan nomor).
    public static class IdServer
    {
        const string Jalur = "/api/method/hris.hris_attendance.integrations.id_finger_api.get_id_finger_berikutnya";

        // True bila server menjawab dengan benar. terbesar = angka terbesar di server (di bawah 99000).
        public static bool Ambil(Store st, out long terbesar, out string site, out string pesan)
        {
            terbesar = 0;
            site = "";
            pesan = "";
            string url = (st.Data.UrlHris ?? "").Trim().TrimEnd('/');
            string token = HrisToken.Ambil(st);
            if (url.Length == 0 || token == null)
            {
                pesan = "Alamat server atau token belum ada di PC ini (Pengaturan > Koneksi HRIS).";
                return false;
            }
            try
            {
                KirimHris.SiapkanJaringan(url);
                int kode;
                string isi = KirimHris.Post(url + Jalur, token, "{}", 20000, out kode);
                if (kode != 200)
                {
                    if (kode == 0) { pesan = "Tidak dapat terhubung ke server: " + KirimHris.Potong(isi, 200); }
                    else if (kode == 401) { pesan = "Token ditolak (HTTP 401). Jangan diulang berkali-kali: 10 kegagalan dalam 10 menit memblokir IP ini sementara."; }
                    else { pesan = "Server menolak permintaan (HTTP " + kode + "). Bila pesan menyebut id_finger_api tidak ditemukan, server perlu dimulai ulang."; }
                    return false;
                }
                if (!MasterBaru.BacaJawabanServer(isi, out terbesar, out site))
                {
                    pesan = "Jawaban server tidak dikenali.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                terbesar = 0;
                pesan = "Gagal menghubungi server: " + ex.Message;
                return false;
            }
        }
    }
}