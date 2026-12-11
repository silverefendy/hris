using System;
using System.Collections.Generic;

namespace HrisDeviceTool.Data
{
    // K1 tahap 2: menulis user dan jari ke SATU mesin.
    // Mengikuti urutan yang sudah terbukti pada uji pemindahan jari.
    // Tidak ada fungsi penghapus. User yang sudah ada tidak diubah.
    // Isi jari tidak pernah dicatat ke log.

    public class JariKirim
    {
        public string Id = "";
        public int Jari;
        public int Flag;
        public string Isi = "";
    }

    public class HasilTulisUser
    {
        public string Id = "";
        public string Nama = "";
        public bool Dilewati;
        public bool UserDibuat;
        public bool UserTerbaca;
        public int JariDitulis;
        public int JariCocok;
        public int JariGagal;
        public string Pesan = "";
        public string Detail = "";
        public bool PerluVerifikasi;

        public bool Sukses
        {
            get { return !Dilewati && UserDibuat && UserTerbaca && JariGagal == 0 && JariCocok == JariDitulis; }
        }
    }

    public static class KirimMesinTulis
    {
        static void Catat(Action<string> c, string s)
        {
            if (c != null) { c(s); }
        }

        static string Sha8(string s)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] h = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s ?? ""));
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < 4; i++) { sb.Append(h[i].ToString("x2")); }
                return sb.ToString();
            }
        }

        static string Bersih(string s)
        {
            return (s ?? "").Trim('\0').Trim();
        }

        static int Kode(object zkObj)
        {
            dynamic zk = zkObj;
            int e = 0;
            try { zk.GetLastError(ref e); } catch { }
            return e;
        }

        public static List<HasilTulisUser> Tulis(object zkObj, List<BarisKirim> daftar,
            Dictionary<string, List<JariKirim>> jariPerId, Action<string> catat)
        {
            List<HasilTulisUser> hasil = new List<HasilTulisUser>();
            if (daftar == null || daftar.Count == 0) { return hasil; }

            dynamic zk = zkObj;
            bool berhenti = false;
            try { zk.RefreshData(1); } catch { }

            try
            {
                zk.EnableDevice(1, false);
                foreach (BarisKirim b in daftar)
                {
                    HasilTulisUser r = new HasilTulisUser();
                    r.Id = b.Id;
                    r.Nama = b.Nama;
                    hasil.Add(r);

                    if (berhenti) { r.Pesan = "tidak diproses (batch berhenti)"; continue; }

                    try { ProsesSatu(zkObj, b, jariPerId, r, catat); }
                    catch (Exception ex) { r.Pesan = "galat: " + ex.Message; }

                    if (!r.Dilewati && !r.Sukses && !r.PerluVerifikasi) { berhenti = true; }
                }
            }
            finally
            {
                try { zk.EnableDevice(1, true); } catch { }
            }
            return hasil;
        }

        // Verifikasi akhir dengan sambungan BARU. Bacaan langsung setelah menulis dalam sambungan yang sama
        // terbukti menyimpang (panjang +8) walau isi di mesin identik (terbukti lewat Ambil sidik jari).
        // Hanya membaca. Hanya memeriksa user yang dibuat dan jarinya ditulis tanpa galat.
        // Bacaan langsung GetUserTmpExStr terbukti lebih panjang 8 karakter (6 byte nol) daripada bacaan massal.
        // Hanya ekor persis "AAAAAAAA" yang diterima; selisih lain tetap dianggap tidak cocok.
        static bool EkorNol(string dibaca, string ditulis)
        {
            return dibaca.Length == ditulis.Length + 8
                && dibaca.StartsWith(ditulis, StringComparison.Ordinal)
                && dibaca.EndsWith("AAAAAAAA", StringComparison.Ordinal);
        }

        public static void Verifikasi(object zkObj, List<HasilTulisUser> hasil,
            Dictionary<string, List<JariKirim>> jariPerId, Action<string> catat)
        {
            dynamic zk = zkObj;
            try { zk.RefreshData(1); } catch { }

            foreach (HasilTulisUser r in hasil)
            {
                if (!r.PerluVerifikasi) { continue; }
                // Samakan dengan simpan snapshot: ReadAllTemplate dulu (sekali), baru baca per jari.
                if (object.ReferenceEquals(r, hasil.Find(delegate(HasilTulisUser x) { return x.PerluVerifikasi; })))
                {
                    try { zk.ReadAllUserID(1); } catch { } // urutan sama dengan skrip uji yang terbukti: ReadAllUserID dulu
                    try { zk.ReadAllTemplate(1); } catch { }
                }

                string n2 = "", pw2 = "";
                int pv2 = 0;
                bool en2 = false;
                bool terbaca = false;
                try { terbaca = zk.SSR_GetUserInfo(1, r.Id, ref n2, ref pw2, ref pv2, ref en2); } catch { terbaca = false; } // wajib sebelum jari dibaca: setelah ReadAllTemplate bacaan jari tanpa ini kosong (terbukti Showroom 11 Des)

                List<JariKirim> daftarJari = null;
                if (jariPerId != null) { jariPerId.TryGetValue(r.Id, out daftarJari); }

                int cocok = 0;
                string rinci = "";
                for (int i = 0; i < r.JariDitulis; i++)
                {
                    JariKirim j = daftarJari[i];
                    int f = 0, l = 0;
                    string t = "";
                    bool ada = false;
                    try { ada = zk.GetUserTmpExStr(1, r.Id, j.Jari, ref f, ref t, ref l); } catch { ada = false; }
                    if (ada && (Bersih(t) == Bersih(j.Isi) || EkorNol(Bersih(t), Bersih(j.Isi)) || CocokJari.SisipanSebelumUjung(Bersih(j.Isi), Bersih(t)))) { cocok++; }
                    else
                    {
                        rinci += (rinci.Length > 0 ? "; " : "") + "jari " + j.Jari + ": terbaca=" + ada + ", panjang " + Bersih(j.Isi).Length + "/" + Bersih(t).Length + ", hash " + Sha8(j.Isi) + "/" + Sha8(t);
                    }
                }

                // SSR_GetUserInfo sudah dipanggil sebelum jari dibaca.
                if (terbaca && cocok == r.JariDitulis)
                {
                    r.UserTerbaca = true;
                    r.JariCocok = cocok;
                    r.PerluVerifikasi = false;
                    r.Detail = "";
                    r.Pesan = "ok (diverifikasi dengan sambungan baru)";
                    Catat(catat, "user " + r.Id + ": terverifikasi dengan sambungan baru, jari cocok " + cocok);
                }
                else
                {
                    if (!terbaca && rinci.Length == 0) { rinci = "user tidak terbaca di sambungan baru"; }
                    r.Pesan = r.Pesan + " | sambungan baru: " + rinci;
                    Catat(catat, "user " + r.Id + ": verifikasi sambungan baru gagal");
                }
            }
        }

        static void ProsesSatu(object zkObj, BarisKirim b, Dictionary<string, List<JariKirim>> jariPerId,
            HasilTulisUser r, Action<string> catat)
        {
            dynamic zk = zkObj;

            string n = "", pw = "";
            int pv = 0;
            bool en = false;
            bool ada = zk.SSR_GetUserInfo(1, b.Id, ref n, ref pw, ref pv, ref en);
            if (ada)
            {
                r.Dilewati = true;
                r.Pesan = "sudah ada di mesin, tidak diubah";
                Catat(catat, "user " + b.Id + " dilewati: sudah ada di mesin");
                return;
            }

            bool okU = zk.SSR_SetUserInfo(1, b.Id, b.Nama, "", 0, true);
            if (!okU)
            {
                r.Pesan = "SSR_SetUserInfo gagal (kode " + Kode(zkObj) + ")";
                Catat(catat, "user " + b.Id + " gagal dibuat");
                return;
            }
            r.UserDibuat = true;
            Catat(catat, "user " + b.Id + " dibuat");

            List<JariKirim> daftarJari = null;
            if (jariPerId != null) { jariPerId.TryGetValue(b.Id, out daftarJari); }

            if (daftarJari != null)
            {
                foreach (JariKirim j in daftarJari)
                {
                    if (string.IsNullOrEmpty(j.Isi))
                    {
                        r.JariGagal++;
                        r.Pesan = "jari " + j.Jari + " kosong, tidak ditulis";
                        break;
                    }
                    bool okT = zk.SetUserTmpExStr(1, b.Id, j.Jari, j.Flag, j.Isi);
                    if (!okT)
                    {
                        r.JariGagal++;
                        r.Pesan = "SetUserTmpExStr gagal pada jari " + j.Jari + " (kode " + Kode(zkObj) + ")";
                        break;
                    }
                    r.JariDitulis++;
                    Catat(catat, "jari " + j.Jari + " ditulis untuk " + b.Id);
                }
            }

            zk.RefreshData(1);

            // Verifikasi dibaca saat mesin aktif kembali agar bacaan sudah final; dinonaktifkan lagi sesudahnya.
            try { zk.EnableDevice(1, true); } catch { }
            System.Threading.Thread.Sleep(1500);
            try { zk.RefreshData(1); } catch { }

            string n2 = "", pw2 = "";
            int pv2 = 0;
            bool en2 = false;
            bool terbaca = zk.SSR_GetUserInfo(1, b.Id, ref n2, ref pw2, ref pv2, ref en2);
            r.UserTerbaca = terbaca;

            for (int i = 0; i < r.JariDitulis; i++)
            {
                JariKirim j = daftarJari[i];
                int f = 0, l = 0;
                string t = "";
                bool ada2 = zk.GetUserTmpExStr(1, b.Id, j.Jari, ref f, ref t, ref l);
                for (int coba = 0; coba < 2 && !(ada2 && Bersih(t) == Bersih(j.Isi)); coba++)
                {
                    System.Threading.Thread.Sleep(800);
                    f = 0; l = 0; t = "";
                    try { zk.RefreshData(1); } catch { }
                    ada2 = zk.GetUserTmpExStr(1, b.Id, j.Jari, ref f, ref t, ref l);
                }
                if (ada2 && Bersih(t) == Bersih(j.Isi)) { r.JariCocok++; }
                else
                {
                    r.Detail += (r.Detail.Length > 0 ? "; " : "") + "jari " + j.Jari + ": terbaca=" + ada2 + ", flag " + j.Flag + "/" + f + ", panjang " + Bersih(j.Isi).Length + "/" + Bersih(t).Length + ", hash " + Sha8(j.Isi) + "/" + Sha8(t);
                }
            }

            try { zk.EnableDevice(1, false); } catch { }
            if (r.Sukses) { r.Pesan = "ok"; }
            else if (r.Pesan.Length == 0)
            {
                r.PerluVerifikasi = r.UserDibuat && r.JariGagal == 0;
                string rinci = r.Detail;
                if (rinci.Length == 0 && !terbaca) { rinci = "user tidak terbaca setelah ditulis"; }
                r.Pesan = "baca ulang tidak cocok" + (rinci.Length > 0 ? " (" + rinci + ")" : "");
            }
            Catat(catat, "user " + b.Id + ": jari ditulis " + r.JariDitulis + ", cocok " + r.JariCocok);
        }
    }
}