using System;
using System.IO;

namespace HrisDeviceTool
{
    // Pilihan tampilan per pengguna Windows. Berkas: %APPDATA%\HrisDeviceTool\tema.cfg
    // Baris: tema=1 atau tema=0, kontrol=1 atau kontrol=0. Bila berkas tidak ada atau rusak: keduanya aktif.
    public static class TemaPilihan
    {
        static bool tema = true;
        static bool kontrol = true;
        static bool dibaca;

        static string Berkas()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HrisDeviceTool", "tema.cfg");
        }

        static void Baca()
        {
            if (dibaca) { return; }
            dibaca = true;
            try
            {
                string b = Berkas();
                if (!File.Exists(b)) { return; }
                foreach (string baris in File.ReadAllLines(b))
                {
                    string s = baris.Trim();
                    if (s == "tema=0") { tema = false; }
                    else if (s == "tema=1") { tema = true; }
                    else if (s == "kontrol=0") { kontrol = false; }
                    else if (s == "kontrol=1") { kontrol = true; }
                }
            }
            catch (Exception) { }
        }

        public static bool TemaAktif { get { Baca(); return tema; } }
        public static bool KontrolAktif { get { Baca(); return kontrol; } }

        public static void Simpan(bool t, bool k)
        {
            tema = t;
            kontrol = k;
            dibaca = true;
            try
            {
                string b = Berkas();
                Directory.CreateDirectory(Path.GetDirectoryName(b));
                File.WriteAllText(b, "tema=" + (t ? "1" : "0") + "\r\n" + "kontrol=" + (k ? "1" : "0") + "\r\n");
            }
            catch (Exception) { }
        }
    }
}