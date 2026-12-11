using System;
using System.Collections.Generic;

namespace HrisDeviceTool
{
    public class HasilHapusUser
    {
        public string Id = "";
        public bool Dihapus;        // SSR_DeleteEnrollData mengembalikan true
        public bool Terverifikasi;  // sambungan baru: user sudah tidak ada
        public string Pesan = "";
        public bool Sukses { get { return Dihapus && Terverifikasi; } }
    }

    // K2 tahap 2: penulis hapus user (beserta jarinya) dari SATU mesin.
    // Hanya SSR_DeleteEnrollData jenis 12. Berhenti di galat pertama.
    // Mesin yang dinonaktifkan selalu diaktifkan lagi (juga saat galat).
    // Bacaan di sambungan yang sama menyesatkan: Verifikasi harus diberi sambungan BARU.
    public static class HapusMesinTulis
    {
        public const int BatasMaks = 100;

        static void Catat(Action<string> c, string s) { if (c != null) { c(s); } }

        public static bool IdUji(string id)
        {
            if (id == null || id.Length != 5 || !id.StartsWith("999", StringComparison.Ordinal)) { return false; }
            foreach (char ch in id) { if (ch < '0' || ch > '9') { return false; } }
            return true;
        }

        // Memeriksa seluruh daftar SEBELUM menyentuh mesin. Mengembalikan "" bila layak.
        public static string Periksa(List<string> ids, bool hanyaIdUji)
        {
            if (ids == null || ids.Count == 0) { return "Daftar ID kosong."; }
            if (ids.Count > BatasMaks) { return "Daftar melebihi batas " + BatasMaks + " ID."; }
            HashSet<string> lihat = new HashSet<string>();
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id)) { return "Ada ID kosong."; }
                if (!lihat.Add(id)) { return "ID dobel: " + id; }
                if (hanyaIdUji && !IdUji(id)) { return "ID bukan ID uji (999xx): " + id; }
            }
            return "";
        }

        public static List<HasilHapusUser> Hapus(object zkObj, List<string> ids, bool hanyaIdUji,
            bool nonaktifkanMesin, Action<string> catat, out string galatBatch)
        {
            List<HasilHapusUser> hasil = new List<HasilHapusUser>();
            galatBatch = "";
            if (zkObj == null) { galatBatch = "Tidak ada sambungan ke mesin."; return hasil; }
            galatBatch = Periksa(ids, hanyaIdUji);
            if (galatBatch.Length > 0) { return hasil; }

            dynamic zk = zkObj;
            bool dinonaktifkan = false;
            try
            {
                if (nonaktifkanMesin)
                {
                    try { zk.EnableDevice(1, false); dinonaktifkan = true; } catch { dinonaktifkan = false; }
                    Catat(catat, "Mesin dinonaktifkan: " + dinonaktifkan);
                }
                foreach (string id in ids)
                {
                    HasilHapusUser h = new HasilHapusUser();
                    h.Id = id;
                    hasil.Add(h);
                    bool ok = false;
                    try { ok = zk.SSR_DeleteEnrollData(1, id, 12); }
                    catch (Exception ex) { h.Pesan = "galat saat menghapus: " + ex.Message; Catat(catat, id + ": " + h.Pesan); break; }
                    if (!ok)
                    {
                        int e = 0;
                        try { zk.GetLastError(ref e); } catch { e = -1; }
                        h.Pesan = "mesin menolak hapus, GetLastError=" + e;
                        Catat(catat, id + ": " + h.Pesan);
                        break;
                    }
                    h.Dihapus = true;
                    Catat(catat, id + ": perintah hapus diterima mesin (belum terverifikasi)");
                }
                try { zk.RefreshData(1); } catch { }
            }
            finally
            {
                if (dinonaktifkan)
                {
                    try { zk.EnableDevice(1, true); } catch { Catat(catat, "PERINGATAN: gagal mengaktifkan mesin kembali!"); }
                }
            }
            return hasil;
        }

        // Beri sambungan BARU (putus, sambung ulang). Menandai Terverifikasi bila user sudah tidak ada.
        public static void Verifikasi(object zkBaru, List<HasilHapusUser> hasil, Action<string> catat)
        {
            if (zkBaru == null || hasil == null) { return; }
            dynamic zk = zkBaru;
            foreach (HasilHapusUser h in hasil)
            {
                if (!h.Dihapus) { continue; }
                string n = ""; string pw = ""; int pv = 0; bool en = false;
                bool masihAda;
                try { masihAda = zk.SSR_GetUserInfo(1, h.Id, ref n, ref pw, ref pv, ref en); }
                catch (Exception ex) { h.Pesan = "verifikasi gagal dibaca: " + ex.Message; continue; }
                if (masihAda) { h.Pesan = "MASIH ADA di mesin (sambungan baru)"; }
                else { h.Terverifikasi = true; h.Pesan = "terhapus (terbukti sambungan baru)"; }
                Catat(catat, h.Id + ": " + h.Pesan);
            }
        }
    }
}
