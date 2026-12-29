using System;
using System.IO;

namespace HrisDeviceTool
{
    // Lama simpan yang bisa diatur user. Pembersihan otomatis aktif setelah pengaturan disimpan sekali.
    public class Retensi
    {
        public int HariKirim = 14;    // salinan CSV yang sudah di-Push, lalu ke tempat sampah (0 = tidak pernah)
        public int HariSampah = 14;   // isi tempat sampah, lalu terhapus permanen
        public int HariCadangan = 30; // cadangan database otomatis (0 = tidak pernah)
        public bool Aktif;

        static string Berkas(string dataDir) { return Path.Combine(dataDir, "retensi.txt"); }

        public static Retensi Muat(string dataDir)
        {
            Retensi r = new Retensi();
            try
            {
                if (!File.Exists(Berkas(dataDir))) { return r; }
                foreach (string baris in File.ReadAllLines(Berkas(dataDir)))
                {
                    string[] p = baris.Split('=');
                    int n;
                    if (p.Length != 2 || !int.TryParse(p[1].Trim(), out n) || n < 0 || n > 3650) { continue; }
                    if (p[0] == "kirim") { r.HariKirim = n; }
                    else if (p[0] == "sampah" && n > 0) { r.HariSampah = n; }
                    else if (p[0] == "cadangan") { r.HariCadangan = n; }
                }
                r.Aktif = true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return r;
        }

        public void Simpan(string dataDir)
        {
            File.WriteAllLines(Berkas(dataDir), new string[] { "kirim=" + HariKirim, "sampah=" + HariSampah, "cadangan=" + HariCadangan });
            Aktif = true;
        }

        // Hanya berkas hdt_sebelum_*.sqlite. Yang paling baru selalu disimpan.
        public int BersihkanCadangan(string folderDb)
        {
            if (!Aktif || HariCadangan <= 0 || !Directory.Exists(folderDb)) { return 0; }
            FileInfo[] ada = new DirectoryInfo(folderDb).GetFiles("hdt_sebelum_*.sqlite");
            Array.Sort(ada, delegate (FileInfo a, FileInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); });
            int n = 0;
            for (int i = 1; i < ada.Length; i++)
            {
                if (ada[i].LastWriteTime.AddDays(HariCadangan) > DateTime.Now && (i < 10 || ada[i].LastWriteTime.AddDays(1) > DateTime.Now)) { continue; }
                try { ada[i].Delete(); n++; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return n;
        }
    }
}
