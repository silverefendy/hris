using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class HasilUnggahBaris
    {
        public bool Ok;
        public string Pesan = "";
    }

    // Tarik dan unggah department lewat token agen yang sama dengan fitur lain.
    // Mengembalikan "" bila berhasil, atau pesan galat.
    public static class DepartmentApi
    {
        const string JalurAmbil = "/api/method/hris.hris_attendance.integrations.karyawan_api.get_department";
        const string JalurSimpan = "/api/method/hris.hris_attendance.integrations.karyawan_api.simpan_department";

        static string PesanGagal(int kode, string isi)
        {
            if (kode == 0) { return "Tidak dapat terhubung ke server: " + KirimHris.Potong(isi, 300); }
            if (kode == 401)
            {
                return "Token ditolak (HTTP 401). Periksa token dan saklar Agent Enabled di HRIS.\r\n"
                    + "Jangan diulang berkali-kali: 10 kegagalan dalam 10 menit memblokir IP ini sementara.";
            }
            Match m = Regex.Match(isi ?? "", "\"exception\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            string rinci = m.Success ? m.Groups[1].Value : isi;
            return "Server menolak permintaan (HTTP " + kode + "): " + KirimHris.Potong(rinci, 400);
        }

        static string Siapkan(Store st, out string url, out string token)
        {
            url = (st.Data.UrlHris ?? "").Trim().TrimEnd('/');
            token = HrisToken.Ambil(st);
            if (url.Length == 0 || token == null)
            {
                return "Alamat server atau token belum ada di PC ini.\r\nIsi lewat Pengaturan > Koneksi HRIS (administrator).";
            }
            KirimHris.SiapkanJaringan(url);
            return "";
        }

        public static string Ambil(Store st, SalinanHris h)
        {
            string url, token;
            string s = Siapkan(st, out url, out token);
            if (s.Length > 0) { return s; }
            int kode;
            string r = KirimHris.Post(url + JalurAmbil, token, "{}", 120000, out kode);
            if (kode != 200) { return PesanGagal(kode, r); }
            try { KaryawanDb.BacaDepartment(r, h); }
            catch (Exception ex) { return "Balasan server tidak terbaca: " + ex.Message; }
            return "";
        }

        // uji = true: server hanya memeriksa, tidak menulis. hasil diisi satu entri per perubahan (urutan sama).
        public static string Unggah(Store st, List<DeptUbah> daftar, bool uji, string oleh, List<HasilUnggahBaris> hasil)
        {
            string url, token;
            string s = Siapkan(st, out url, out token);
            if (s.Length > 0) { return s; }

            List<object> perubahan = new List<object>();
            foreach (DeptUbah u in daftar)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["aksi"] = u.Aksi;
                if (u.Aksi == "ubah")
                {
                    d["kode"] = u.Kode;
                    d["induk"] = u.Induk;
                    d["is_active"] = u.Aktif;
                }
                else
                {
                    d["nama"] = u.Nama;
                    d["company"] = u.Company;
                    d["induk"] = u.Induk;
                    d["is_group"] = u.IsGroup;
                    d["is_active"] = u.Aktif;
                }
                perubahan.Add(d);
            }
            Dictionary<string, object> badan = new Dictionary<string, object>();
            badan["perubahan"] = perubahan;
            badan["uji"] = uji ? 1 : 0;
            badan["oleh"] = oleh ?? "";
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;

            int kode;
            string r = KirimHris.Post(url + JalurSimpan, token, js.Serialize(badan), 120000, out kode);
            if (kode != 200) { return PesanGagal(kode, r); }
            try
            {
                IDictionary<string, object> akar = js.DeserializeObject(r) as IDictionary<string, object>;
                IDictionary<string, object> pesan = (akar == null) ? null : akar["message"] as IDictionary<string, object>;
                IList baris = (pesan == null) ? null : pesan["hasil"] as IList;
                if (baris == null) { return "Balasan server tidak sesuai (bagian hasil tidak ada)."; }
                if (baris.Count != daftar.Count) { return "Balasan server tidak sesuai: jumlah hasil " + baris.Count + ", dikirim " + daftar.Count + "."; }
                foreach (object o in baris)
                {
                    IDictionary<string, object> b = o as IDictionary<string, object>;
                    HasilUnggahBaris h = new HasilUnggahBaris();
                    if (b != null)
                    {
                        object ok;
                        h.Ok = b.TryGetValue("ok", out ok) && ok != null && Convert.ToBoolean(ok);
                        object ps;
                        h.Pesan = b.TryGetValue("pesan", out ps) && ps != null ? Convert.ToString(ps) : "";
                    }
                    hasil.Add(h);
                }
            }
            catch (Exception ex) { return "Balasan server tidak terbaca: " + ex.Message; }
            return "";
        }
    }
}