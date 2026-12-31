using System;

namespace HrisDeviceTool
{
    // Colokan koneksi mesin. Dipasang oleh MainForm, dipakai layar kirim.
    // Selama belum dipasang (null), layar kirim hanya menampilkan pesan dan tidak menulis apa pun.
    public static class HubunganMesin
    {
        public static Func<string, object> Buka;
        public static Action<object> Tutup;
        public static Func<System.Collections.Generic.List<string>> Nama;
    }
}