using System;
using HrisDeviceTool;
class UjiCocokJari
{
    static int ok = 0, gagal = 0;
    static void T(string nama, bool harus, bool hasil)
    { if (harus == hasil) ok++; else { gagal++; Console.WriteLine("GAGAL: " + nama); } }
    static void Main()
    {
        string m = new string('x', 1262) + "YZ";
        string b = m.Substring(0, 1262) + "12345678" + "YZ";
        T("1272 sesuai pola", true, CocokJari.SisipanSebelumUjung(m, b));
        T("sisipan apa pun diterima", true, CocokJari.SisipanSebelumUjung(m, m.Substring(0,1262)+"AAAAAAAA"+"YZ"));
        T("isian sama persis (tanpa sisipan) ditolak", false, CocokJari.SisipanSebelumUjung(m, m));
        T("sisipan di ujung ditolak", false, CocokJari.SisipanSebelumUjung(m, m + "AAAAAAAA"));
        T("sisipan di awal ditolak", false, CocokJari.SisipanSebelumUjung(m, "AAAAAAAA" + m));
        T("sisipan 1 posisi geser ditolak", false, CocokJari.SisipanSebelumUjung(m, m.Substring(0,1263)+"12345678"+"Z"));
        T("ujung beda ditolak", false, CocokJari.SisipanSebelumUjung(m, m.Substring(0,1262)+"12345678"+"YQ"));
        T("isi tengah beda ditolak", false, CocokJari.SisipanSebelumUjung(m, "Q"+m.Substring(1,1261)+"12345678"+"YZ"));
        T("panjang 1273 ditolak", false, CocokJari.SisipanSebelumUjung(m, b + "A"));
        T("baca kosong ditolak", false, CocokJari.SisipanSebelumUjung(m, ""));
        T("tulis null", false, CocokJari.SisipanSebelumUjung(null, b));
        T("baca null", false, CocokJari.SisipanSebelumUjung(m, null));
        T("tulis 1 karakter ditolak", false, CocokJari.SisipanSebelumUjung("a", "a12345678"));
        T("tulis 2 karakter, sisipan di awal", true, CocokJari.SisipanSebelumUjung("ab", "12345678ab"));
        T("huruf besar-kecil dibedakan", false, CocokJari.SisipanSebelumUjung("ab", "12345678AB"));
        Console.WriteLine("Lulus: " + ok + "  Gagal: " + gagal);
        Environment.Exit(gagal == 0 ? 0 : 1);
    }
}
