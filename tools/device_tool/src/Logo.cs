using System;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace HrisDeviceTool
{
    // Logo dan ikon perusahaan: ditanam sebagai resource saat build (assets\logo.png, assets\logo.ico).
    // Bila tidak ada, semua metode mengembalikan null dan aplikasi tetap berjalan.
    public static class Logo
    {
        static Image gambar;
        static bool gambarSudah;
        static Icon ikon;
        static bool ikonSudah;

        public static Image Ambil()
        {
            if (gambarSudah) { return gambar; }
            gambarSudah = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("HrisDeviceTool.logo.png"))
                {
                    if (s != null)
                    {
                        using (Image mentah = Image.FromStream(s)) { gambar = new Bitmap(mentah); }
                    }
                }
            }
            catch (Exception) { gambar = null; }
            return gambar;
        }

        public static Icon Ikon()
        {
            if (ikonSudah) { return ikon; }
            ikonSudah = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("HrisDeviceTool.logo.ico"))
                {
                    if (s != null) { ikon = new Icon(s); }
                }
            }
            catch (Exception) { ikon = null; }
            return ikon;
        }
    }
}