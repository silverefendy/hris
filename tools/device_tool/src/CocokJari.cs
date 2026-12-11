namespace HrisDeviceTool
{
    // Logika murni (tanpa mesin): apakah bacaan jari dari mesin = isi yang ditulis
    // ditambah 8 karakter sisipan tepat 2 karakter sebelum ujung.
    // Dasar: bandingkan_jari.ps1, 11 Des 2026, 99901 jari 9, dua mesin (posisi 1262 dari 1272).
    public static class CocokJari
    {
        public const int PanjangSisipan = 8;
        public const int GeserDariUjung = 2;

        public static bool SisipanSebelumUjung(string tulis, string baca)
        {
            if (tulis == null || baca == null) return false;
            if (tulis.Length < GeserDariUjung) return false;
            if (baca.Length != tulis.Length + PanjangSisipan) return false;
            int p = tulis.Length - GeserDariUjung;
            string tanpa = baca.Remove(p, PanjangSisipan);
            return string.CompareOrdinal(tanpa, tulis) == 0;
        }
    }
}
