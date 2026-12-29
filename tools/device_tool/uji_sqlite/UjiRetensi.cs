using System;
using System.IO;
using HrisDeviceTool;

class UjiRetensi
{
    static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "uji_retensi_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            for (int i = 2; i <= 15; i++)
            {
                string f = Path.Combine(dir, "hdt_sebelum_uji_" + i + ".sqlite");
                File.WriteAllText(f, "x");
                File.SetLastWriteTime(f, DateTime.Now.AddDays(-i));
            }
            File.WriteAllText(Path.Combine(dir, "hdt.sqlite"), "x");
            Retensi r = new Retensi();
            bool mati = r.BersihkanCadangan(dir) == 0;
            r.Aktif = true;
            int n = r.BersihkanCadangan(dir);
            bool ok = mati && n == 4
                && File.Exists(Path.Combine(dir, "hdt.sqlite"))
                && File.Exists(Path.Combine(dir, "hdt_sebelum_uji_11.sqlite"))
                && !File.Exists(Path.Combine(dir, "hdt_sebelum_uji_12.sqlite"));
            Console.WriteLine((ok ? "LULUS" : "GAGAL") + " - terhapus " + n + " (harapan 4)");
            return ok ? 0 : 1;
        }
        finally { Directory.Delete(dir, true); }
    }
}
