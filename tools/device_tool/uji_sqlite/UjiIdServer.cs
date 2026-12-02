using System;
using HrisDeviceTool.Data;

public static class UjiIdServer
{
    static int lulus;
    static int gagal;

    static void Cek(string kode, string teks, bool ok, string rinci)
    {
        if (ok) { lulus++; } else { gagal++; }
        Console.WriteLine((ok ? "  OK    " : "  GAGAL ") + kode + " " + teks + (string.IsNullOrEmpty(rinci) ? "" : "  |  " + rinci));
    }

    public static int Main()
    {
        long t;
        string s;
        bool a = MasterBaru.BacaJawabanServer("{\"message\": {\"berikutnya\": \"12274\", \"terbesar\": 12273, \"site\": \"hris-uji.local\", \"batas_atas\": 99000}}", out t, out s);
        Cek("S1", "jawaban benar: terbesar 12273, site terbaca", a && t == 12273 && s == "hris-uji.local", a + "/" + t + "/" + s);

        bool b = MasterBaru.BacaJawabanServer("{\"message\": {\"terbesar\": \"12300\"}}", out t, out s);
        Cek("S2", "terbesar berupa teks angka tetap terbaca, site kosong", b && t == 12300 && s == "", b + "/" + t);

        bool c1 = MasterBaru.BacaJawabanServer("{\"exception\": \"frappe.exceptions.ValidationError: Rentang ID Finger habis\"}", out t, out s);
        bool c2 = MasterBaru.BacaJawabanServer("{\"message\": {\"berikutnya\": \"12274\"}}", out t, out s);
        bool c3 = MasterBaru.BacaJawabanServer("{\"message\": {\"terbesar\": \"abc\"}}", out t, out s);
        bool c4 = MasterBaru.BacaJawabanServer("{\"message\": {\"terbesar\": -5}}", out t, out s);
        Cek("S3", "jawaban salah ditolak: pengecualian server, tanpa field terbesar, bukan angka, negatif",
            !c1 && !c2 && !c3 && !c4 && t == 0, c1 + "/" + c2 + "/" + c3 + "/" + c4);

        bool d1 = MasterBaru.BacaJawabanServer("", out t, out s);
        bool d2 = MasterBaru.BacaJawabanServer("<html>502 Bad Gateway</html>", out t, out s);
        bool d3 = MasterBaru.BacaJawabanServer(null, out t, out s);
        Cek("S4", "kosong, bukan JSON, dan null ditolak tanpa galat", !d1 && !d2 && !d3, d1 + "/" + d2 + "/" + d3);

        Console.WriteLine();
        Console.WriteLine("Hasil: " + lulus + " lulus, " + gagal + " gagal");
        return gagal == 0 ? 0 : 1;
    }
}