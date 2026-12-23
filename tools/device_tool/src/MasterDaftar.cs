using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Text;

namespace HrisDeviceTool.Data
{
    public enum SaringMaster { Semua = 0, Draf = 1, Konflik = 2, BelumDiHris = 3, NamaKosong = 4 }

    public class BarisMaster
    {
        public string Id = "";
        public string Nama = "";
        public int? Privilege;
        public string Kartu = "";
        public string Dokumen = "";
        public string NoInduk = "";
        public string Department = "";
        public string Status = "";
        public string Sumber = "";
        public string Diubah = "";
        public int JumlahMesin;
        public string Catatan = "";
    }

    // Data untuk layar Master user. Hanya membaca; tidak menulis dan tidak menyentuh mesin.
    public static class DaftarMaster
    {
        static string T(SQLiteDataReader r, int i)
        {
            if (r.IsDBNull(i)) { return ""; }
            return Convert.ToString(r.GetValue(i));
        }

        public static string NamaPrivilege(int? p)
        {
            if (!p.HasValue) { return ""; }
            switch (p.Value)
            {
                case 0: return "User";
                case 1: return "Enroller";
                case 2: return "Admin";
                case 3: return "Super admin";
            }
            return p.Value.ToString();
        }

        public static int BandingId(string a, string b)
        {
            long x, y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) { return x.CompareTo(y); }
            return string.CompareOrdinal(a, b);
        }

        // Isi user_master, ditambah catatan konflik dan jumlah mesin dari penyusunan ulang (hanya membaca).
        public static List<BarisMaster> Muat(SQLiteConnection c)
        {
            Dictionary<string, MasterBaris> hitung = new Dictionary<string, MasterBaris>();
            MasterLaporan lap = MasterUser.Hitung(c);
            foreach (MasterBaris b in lap.Baris) { hitung[b.IdMesin] = b; }

            List<BarisMaster> hasil = new List<BarisMaster>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, nama_mesin, privilege, nomor_kartu, dokumen_hris, status, sumber, diubah, no_induk, COALESCE(NULLIF(TRIM(department), ''), (SELECT k.department FROM karyawan_hris k WHERE k.id_finger = user_master.id_mesin LIMIT 1)) AS department FROM user_master", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    BarisMaster m = new BarisMaster();
                    m.Id = T(r, 0);
                    m.Nama = T(r, 1);
                    if (!r.IsDBNull(2)) { m.Privilege = Convert.ToInt32(r.GetValue(2)); }
                    m.Kartu = T(r, 3);
                    m.Dokumen = T(r, 4);
                    m.Status = T(r, 5);
                    m.Sumber = T(r, 6);
                    m.Diubah = T(r, 7);
                    m.NoInduk = T(r, 8);
                    m.Department = T(r, 9);
                    MasterBaris h;
                    if (hitung.TryGetValue(m.Id, out h))
                    {
                        m.JumlahMesin = h.JumlahMesin;
                        if (m.Status == "draf" || m.Status == "konflik") { m.Catatan = string.Join("; ", h.Catatan.ToArray()); }
                    }
                    hasil.Add(m);
                }
            }
            hasil.Sort(delegate(BarisMaster a, BarisMaster b) { return BandingId(a.Id, b.Id); });
            return hasil;
        }

        public static bool Cocok(BarisMaster b, SaringMaster saring, string cari)
        {
            switch (saring)
            {
                case SaringMaster.Draf: if (b.Status != "draf") { return false; } break;
                case SaringMaster.Konflik: if (b.Status != "konflik") { return false; } break;
                case SaringMaster.BelumDiHris: if (b.Dokumen.Length > 0) { return false; } break;
                case SaringMaster.NamaKosong: if (b.Nama.Length > 0) { return false; } break;
            }
            if (string.IsNullOrEmpty(cari)) { return true; }
            string q = cari.Trim();
            if (q.Length == 0) { return true; }
            return b.Id.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || b.Nama.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || b.Dokumen.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                || b.NoInduk.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static string Kutip(string s)
        {
            if (s == null) { return ""; }
            if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) { return s; }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        // CSV tanpa nomor kartu dan tanpa template jari.
        public static string Csv(List<BarisMaster> daftar)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("ID,Nama,Privilege,Kartu,Dokumen HRIS,No Induk,Departemen,Status,Sumber,Diubah,Jumlah mesin,Catatan\r\n");
            foreach (BarisMaster b in daftar)
            {
                sb.Append(Kutip(b.Id)).Append(',')
                  .Append(Kutip(b.Nama)).Append(',')
                  .Append(Kutip(NamaPrivilege(b.Privilege))).Append(',')
                  .Append(b.Kartu.Length > 0 ? "Ada" : "-").Append(',')
                  .Append(Kutip(b.Dokumen)).Append(',')
                  .Append(Kutip(b.NoInduk)).Append(',')
                  .Append(Kutip(b.Department)).Append(',')
                  .Append(Kutip(b.Status)).Append(',')
                  .Append(Kutip(b.Sumber)).Append(',')
                  .Append(Kutip(b.Diubah)).Append(',')
                  .Append(b.JumlahMesin).Append(',')
                  .Append(Kutip(b.Catatan)).Append("\r\n");
            }
            return sb.ToString();
        }
    }
}