using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Tab "Rencana kirim": membandingkan hasil aturan penempatan dengan snapshot user mesin di database lokal.
    // Hanya membaca database lokal. Tidak menulis apa pun ke mesin, HRIS, atau user_master.
    public class RencanaPanel : UserControl
    {
        const string SemuaKat = "(semua kategori)";
        SplitContainer split;
        DataGridView gMesin;
        DataGridView gDetail;
        ComboBox cmbKat;
        TextBox txtCari;
        Label lblInfo;
        List<RencanaMesin> data = new List<RencanaMesin>();
        List<string[]> belumMasuk = new List<string[]>();
        bool mengisi;
        bool pemisahDiatur; Dictionary<string, string> deptId = new Dictionary<string, string>();

        // Lebar kolom dipakai sebagai bobot: kolom otomatis mengisi lebar tabel, tanpa scroll mendatar.
        static DataGridView Grid(string[] kolom, int[] lebar)
        {
            DataGridView g = new DataGridView();
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.BackgroundColor = Color.White;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            for (int i = 0; i < kolom.Length; i++)
            {
                g.Columns.Add("k" + i, kolom[i]);
                g.Columns[i].FillWeight = lebar[i];
                g.Columns[i].MinimumWidth = lebar[i] < 70 ? lebar[i] : 70;
            }
            return g;
        }

        public RencanaPanel()
        {
            gMesin = Grid(new string[] { "Mesin", "Snapshot diambil", "Umur (hari)", "ID di mesin", "Perlu ditambah", "Sudah sesuai", "Nama berbeda", "Di luar aturan", "Tak dikenal", "Keterangan" },
                new int[] { 110, 140, 70, 80, 90, 90, 90, 90, 80, 220 });
            gMesin.Dock = DockStyle.Fill;
            gMesin.SelectionChanged += delegate { if (!mengisi) { IsiDetail(); } };

            gDetail = Grid(new string[] { "ID Finger", "Nama (master)", "Nama (mesin)", "Kategori", "Department" }, new int[] { 90, 220, 220, 150, 220 }); gDetail.Columns[4].DisplayIndex = 3;
            gDetail.Dock = DockStyle.Fill;

            Panel barFilter = new Panel();
            barFilter.Dock = DockStyle.Top;
            barFilter.Height = 34;
            Label l1 = new Label();
            l1.Text = "Kategori";
            l1.AutoSize = true;
            l1.Location = new Point(4, 9);
            barFilter.Controls.Add(l1);
            cmbKat = new ComboBox();
            cmbKat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbKat.Location = new Point(64, 5);
            cmbKat.Width = 220;
            cmbKat.Items.Add(SemuaKat);
            foreach (string k in PenempatanRencana.SemuaKategori) { cmbKat.Items.Add(k); }
            cmbKat.SelectedIndex = 0;
            cmbKat.SelectedIndexChanged += delegate { IsiDetail(); };
            barFilter.Controls.Add(cmbKat);
            Label l2 = new Label();
            l2.Text = "Cari";
            l2.AutoSize = true;
            l2.Location = new Point(300, 9);
            barFilter.Controls.Add(l2);
            txtCari = new TextBox();
            txtCari.Location = new Point(334, 5);
            txtCari.Width = 220;
            txtCari.TextChanged += delegate { IsiDetail(); };
            barFilter.Controls.Add(txtCari);
            lblInfo = new Label();
            lblInfo.AutoSize = true;
            lblInfo.Location = new Point(570, 9);
            barFilter.Controls.Add(lblInfo);

            // Pemisah yang bisa digeser: atas = tabel mesin, bawah = kategori dan rincian.
            // Bila jendela dibesarkan, tambahan tinggi seluruhnya untuk tabel rincian (panel atas tetap).
            split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.FixedPanel = FixedPanel.Panel1;
            split.SplitterWidth = 8;
            split.Panel1.Controls.Add(gMesin);
            split.Panel2.Controls.Add(gDetail);
            split.Panel2.Controls.Add(barFilter);
            split.SizeChanged += delegate { AturPemisahAwal(); };

            Label petunjuk = new Label();
            petunjuk.Dock = DockStyle.Top;
            petunjuk.Height = 22;
            petunjuk.Padding = new Padding(4, 4, 0, 0);
            petunjuk.Text = "Pilih satu mesin untuk melihat rincian. Geser pemisah di tengah untuk mengatur tinggi tabel. Snapshot diperbarui lewat menu Karyawan > Ambil user dari mesin...";

            Panel atas = new Panel();
            atas.Dock = DockStyle.Top;
            atas.Height = 78;
            Control bMuat = Gaya.Tombol("Muat ulang", 100, delegate { Muat(); });
            bMuat.Location = new Point(4, 4);
            atas.Controls.Add(bMuat);
            Control bMesin = Gaya.Tombol("Ekspor mesin ini...", 150, delegate { EksporMesin(); });
            bMesin.Location = new Point(110, 4);
            atas.Controls.Add(bMesin);
            Control bSemua = Gaya.Tombol("Ekspor semua...", 130, delegate { EksporSemua(); });
            bSemua.Location = new Point(266, 4);
            atas.Controls.Add(bSemua);
            Control bBelum = Gaya.Tombol("ID belum masuk aturan...", 190, delegate { EksporBelumMasuk(); });
            bBelum.Location = new Point(402, 4);
            atas.Controls.Add(bBelum);
            Control bKirim = Gaya.Tombol("Kirim user ke mesin...", 190, delegate { KirimKeMesin(); });
            bKirim.Location = new Point(602, 4);
            atas.Controls.Add(bKirim);
            Control bHapus = Gaya.Tombol("Hapus user dari mesin...", 190, delegate { HapusDariMesin(); });
            bHapus.Location = new Point(602, 42);
            atas.Controls.Add(bHapus);
            Control bUbahNama = Gaya.Tombol("Perbarui nama di mesin...", 190, delegate { UbahNamaDiMesin(); });
            bUbahNama.Location = new Point(802, 42);
            atas.Controls.Add(bUbahNama);
            Label cat = new Label();
            cat.Text = "Hitungan saja. Kirim lewat tombol di kiri.";
            cat.AutoSize = true;
            cat.Location = new Point(802, 13);
            atas.Controls.Add(cat);

            Controls.Add(split);
            Controls.Add(petunjuk);
            Controls.Add(atas);
        }

        // Dijalankan sekali: tinggi panel atas disesuaikan dengan jumlah mesin. Setelah itu pengguna bebas menggeser.
        void AturPemisahAwal()
        {
            if (pemisahDiatur || split == null || gMesin.Rows.Count == 0 || split.Height < 260) { return; }
            try
            {
                split.Panel1MinSize = 60;
                split.Panel2MinSize = 120;
                int mau = gMesin.ColumnHeadersHeight + gMesin.Rows.Count * gMesin.RowTemplate.Height + 30;
                int maks = split.Height - split.Panel2MinSize - split.SplitterWidth;
                if (mau > maks) { mau = maks; }
                if (mau < 60) { mau = 60; }
                split.SplitterDistance = mau;
                pemisahDiatur = true;
            }
            catch (Exception) { }
        }

        static string Teks(SQLiteDataReader r, int i)
        {
            if (r.IsDBNull(i)) { return ""; }
            return Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture).Trim();
        }

        static List<SnapRow> BacaSnapshot(SQLiteConnection c)
        {
            List<SnapRow> l = new List<SnapRow>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT mesin, id_mesin, nama, diambil FROM user_mesin", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    SnapRow s = new SnapRow();
                    s.Mesin = Teks(r, 0);
                    s.Id = Teks(r, 1);
                    s.Nama = Teks(r, 2);
                    s.Diambil = Teks(r, 3);
                    if (s.Id.Length == 0) { continue; }
                    l.Add(s);
                }
            }
            return l;
        }

        public void Muat()
        {
            // Kursor tunggu memakai UseWaitCursor agar tidak mengunci kursor panel.
            try
            {
                UseWaitCursor = true;
                string berkas = HdtDatabase.BerkasDefault();
                if (!File.Exists(berkas))
                {
                    data = new List<RencanaMesin>();
                    belumMasuk = new List<string[]>();
                }
                else
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                    {
                        PenempatanHasil h = PenempatanDb.Hitung(c);
                        Dictionary<string, string> nama = PenempatanDb.NamaSemuaId(c);
                        List<string> mesin = PenempatanPilihan.Mesin(c);
                        List<SnapRow> snap = BacaSnapshot(c);
                        data = PenempatanRencana.Hitung(h.PerId, nama, snap, mesin, DateTime.Now, h.PerIdHapus, h.Konflik); deptId = BacaDept(c);
                        belumMasuk = PenempatanDb.DaftarBelumMasuk(c, h);
                    }
                }
                IsiMesin();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat rencana kirim: " + ex.Message, "Rencana kirim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        RencanaMesin MesinTerpilih()
        {
            if (gMesin.CurrentRow == null) { return null; }
            return gMesin.CurrentRow.Tag as RencanaMesin;
        }

        static Dictionary<string, string> BacaDept(SQLiteConnection c)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            using (SQLiteCommand cmd = new SQLiteCommand("SELECT m.id_mesin, COALESCE(NULLIF(TRIM(m.department), ''), k.department) FROM user_master m LEFT JOIN karyawan_hris k ON k.dokumen = m.dokumen_hris", c))
            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read()) { if (!r.IsDBNull(0)) { d[Teks(r, 0)] = Teks(r, 1); } }
            }
            return d;
        }

        string DeptDari(string id)
        {
            string v;
            return deptId.TryGetValue(id, out v) ? v : "";
        }

        static Color WarnaKat(string kat)
        {
            if (kat == PenempatanRencana.KatHapus) { return Color.FromArgb(255, 205, 205); }
            if (kat == PenempatanRencana.KatKonflik) { return Color.FromArgb(255, 180, 120); }
            if (kat == PenempatanRencana.KatTambah) { return Color.FromArgb(255, 235, 205); }
            if (kat == PenempatanRencana.KatNamaBeda) { return Color.FromArgb(255, 250, 205); }
            if (kat == PenempatanRencana.KatLuar) { return Color.FromArgb(230, 230, 250); }
            if (kat == PenempatanRencana.KatTakDikenal) { return Color.FromArgb(255, 220, 220); }
            return Color.White;
        }

        void IsiMesin()
        {
            RencanaMesin lama = MesinTerpilih();
            string pilihan = lama == null ? "" : lama.Mesin;
            mengisi = true;
            try
            {
                gMesin.Rows.Clear();
                int pilihIdx = -1;
                foreach (RencanaMesin rm in data)
                {
                    string ket = "";
                    if (!rm.AdaSnapshot) { ket = "Belum ada snapshot"; }
                    else if (rm.Usang) { ket = "Usang (lebih dari " + PenempatanRencana.BatasUsangHari + " hari)"; }
                    bool ada = rm.AdaSnapshot;
                    int i = gMesin.Rows.Add(rm.Mesin, rm.Diambil, rm.UmurHari < 0 ? "" : rm.UmurHari.ToString(),
                        ada ? (object)rm.DiMesin : "", ada ? (object)rm.Ditambah : "", ada ? (object)rm.Sesuai : "",
                        ada ? (object)rm.NamaBeda : "", ada ? (object)rm.DiLuarAturan : "", ada ? (object)rm.TidakDikenal : "", ket);
                    gMesin.Rows[i].Tag = rm;
                    if (!ada || rm.Usang) { gMesin.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230); }
                    if (rm.Mesin == pilihan) { pilihIdx = i; }
                }
                if (gMesin.Rows.Count > 0)
                {
                    if (pilihIdx < 0) { pilihIdx = 0; }
                    gMesin.CurrentCell = gMesin.Rows[pilihIdx].Cells[0];
                    gMesin.Rows[pilihIdx].Selected = true;
                }
            }
            finally
            {
                mengisi = false;
            }
            AturPemisahAwal();
            IsiDetail();
        }

        // K1 tahap 3b: layar kirim user ke satu mesin. Pekerjaan nyata diberikan lewat delegasi.
        void KirimKeMesin()
        {
            RencanaMesin rm = MesinTerpilih();
            if (rm == null) { MessageBox.Show(this, "Pilih satu mesin dulu.", "Kirim user ke mesin"); return; }
            if (!rm.AdaSnapshot) { MessageBox.Show(this, "Mesin ini belum punya snapshot. Ambil dulu lewat menu Karyawan.", "Kirim user ke mesin"); return; }
            if (HubunganMesin.Buka == null || HubunganMesin.Tutup == null)
            {
                MessageBox.Show(this, "Pengiriman belum tersambung ke koneksi mesin aplikasi.", "Kirim user ke mesin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string namaMesin = rm.Mesin;
            RencanaMesin dipilih = rm;
            KirimMesinKonteks k = new KirimMesinKonteks();
            k.NamaMesin = namaMesin;

            k.Catat = delegate (string s)
            {
                try { AuditLog.Kat = "sistem"; AuditLog.Tulis("Kirim user ke mesin", s); } catch (Exception) { }
            };

            k.TarikIdDiMesin = delegate
            {
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null) { return null; }
                    List<string[]> users = Dev.ListUsers(zk, 20000);
                    if (users == null) { return null; }
                    if (users.Count == 0 && dipilih.DiMesin > 0) { return null; }
                    HashSet<string> ids = new HashSet<string>();
                    foreach (string[] u in users)
                    {
                        if (u != null && u.Length > 0 && u[0] != null && u[0].Trim().Length > 0) { ids.Add(u[0].Trim()); }
                    }
                    return ids;
                }
                catch (Exception) { return null; }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
            };

            k.HitungCalon = delegate (HashSet<string> idDi)
            {
                List<CalonKirim> hasilCalon = new List<CalonKirim>();
                foreach (RencanaBaris rb in dipilih.Baris)
                {
                    if (rb.Kategori == PenempatanRencana.KatTambah || rb.Kategori == PenempatanRencana.KatSesuai || rb.Kategori == PenempatanRencana.KatNamaBeda)
                    {
                        CalonKirim cal = new CalonKirim();
                        cal.Id = rb.Id;
                        cal.Nama = rb.NamaMaster;
                        hasilCalon.Add(cal);
                    }
                }
                return hasilCalon;
            };

            k.BacaJari = delegate (List<string> ids)
            {
                try
                {
                    using (SQLiteConnection kon = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    {
                        byte[] kunciMaster = Brankas.Buka(kon);
                        if (kunciMaster == null) { return null; }
                        return KirimJariMaster.Baca(kon, kunciMaster, ids);
                    }
                }
                catch (Exception) { return null; }
            };

            k.HitungKonflik = delegate
            {
                try
                {
                    using (SQLiteConnection kon = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    {
                        return HrisDeviceTool.Data.KirimJariKonflik.Hitung(kon);
                    }
                }
                catch (Exception) { return null; }
            };

            k.Kirim = delegate (List<BarisKirim> daftar, Dictionary<string, List<JariKirim>> jari)
            {
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null)
                    {
                        List<HasilTulisUser> gagal = new List<HasilTulisUser>();
                        foreach (BarisKirim br in daftar)
                        {
                            HasilTulisUser h = new HasilTulisUser();
                            h.Id = br.Id;
                            h.Nama = br.Nama;
                            h.Pesan = "gagal tersambung ke mesin, tidak diproses";
                            gagal.Add(h);
                        }
                        return gagal;
                    }
                    List<HasilTulisUser> hasilKirim = KirimMesinTulis.Tulis(zk, daftar, jari, k.Catat);

                    // Verifikasi akhir dengan sambungan baru (bacaan langsung setelah menulis tidak bisa dipercaya).
                    bool perluVerif = false;
                    foreach (HasilTulisUser hv in hasilKirim) { if (hv.PerluVerifikasi) { perluVerif = true; } }
                    if (perluVerif)
                    {
                        try { HubunganMesin.Tutup(zk); } catch (Exception) { }
                        zk = null;
                        System.Threading.Thread.Sleep(2000);
                        object zkVerif = null;
                        try
                        {
                            zkVerif = HubunganMesin.Buka(namaMesin);
                            if (zkVerif != null) { KirimMesinTulis.Verifikasi(zkVerif, hasilKirim, jari, k.Catat); }
                            else { k.Catat("Verifikasi sambungan baru: gagal tersambung, hasil belum terverifikasi"); }
                        }
                        finally
                        {
                            if (zkVerif != null) { try { HubunganMesin.Tutup(zkVerif); } catch (Exception) { } }
                        }
                    }
                    return hasilKirim;
                }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
            };

            using (KirimMesinForm f = new KirimMesinForm(k)) { f.ShowDialog(this); }
        }

        void HapusDariMesin()
        {
            if (!Peran.Boleh("OnHapusMesin")) { return; }
            RencanaMesin rm = MesinTerpilih();
            if (rm == null) { MessageBox.Show(this, "Pilih satu mesin dulu.", "Hapus user dari mesin"); return; }
            if (HubunganMesin.Buka == null || HubunganMesin.Tutup == null)
            {
                MessageBox.Show(this, "Penghapusan belum tersambung ke koneksi mesin aplikasi.", "Hapus user dari mesin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string namaMesin = rm.Mesin;
            RencanaMesin dipilih = rm;
            HapusMesinKonteks k = new HapusMesinKonteks();
            k.NamaMesin = namaMesin;

            k.Catat = delegate (string s)
            {
                try { AuditLog.Kat = "sistem"; AuditLog.Tulis("Hapus user dari mesin", s); } catch (Exception) { }
            };

            k.TarikUserDiMesin = delegate
            {
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null) { return null; }
                    List<string[]> users = Dev.ListUsers(zk, 20000);
                    if (users == null) { return null; }
                    if (users.Count == 0 && dipilih.DiMesin > 0) { return null; }
                    k.Admin.Clear();
                    Dictionary<string, string> daftar = new Dictionary<string, string>();
                    foreach (string[] u in users)
                    {
                        if (u != null && u.Length > 1 && u[0] != null && u[0].Trim().Length > 0)
                        {
                            string id = u[0].Trim();
                            if (!daftar.ContainsKey(id)) { daftar[id] = (u[1] ?? "").Trim(); }
                            if (u.Length < 3 || u[2] != "0") { k.Admin.Add(id); }
                        }
                    }
                    return daftar;
                }
                catch (Exception) { return null; }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
            };

            k.BacaKelompok = delegate
            {
                try
                {
                    using (SQLiteConnection kon = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    {
                        DataKelompok d = new DataKelompok();
                        using (SQLiteCommand cmd = new SQLiteCommand("SELECT m.id_mesin, COALESCE(NULLIF(TRIM(m.department), ''), h.department) FROM user_master m LEFT JOIN karyawan_hris h ON h.dokumen = m.dokumen_hris", kon))
                        using (SQLiteDataReader rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                if (rd.IsDBNull(0) || rd.IsDBNull(1)) { continue; }
                                d.DeptId[rd.GetValue(0).ToString().Trim()] = rd.GetValue(1).ToString().Trim();
                            }
                        }
                        using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama, induk FROM department_hris", kon))
                        using (SQLiteDataReader rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                if (rd.IsDBNull(0) || rd.IsDBNull(1)) { continue; }
                                d.Induk[rd.GetValue(0).ToString().Trim()] = rd.GetValue(1).ToString().Trim();
                            }
                        }
                        foreach (KeyValuePair<string, List<string>> kv in PenempatanDb.Hitung(kon).PerIdHapus)
                        {
                            foreach (string m in kv.Value)
                            {
                                if (string.Equals(m, namaMesin, StringComparison.OrdinalIgnoreCase)) { d.DaftarHapus.Add(kv.Key); }
                            }
                        }
                        foreach (KeyValuePair<string, List<string>> kv in PenempatanDb.Hitung(kon).PerId)
                        {
                            foreach (string m in kv.Value)
                            {
                                if (string.Equals(m, namaMesin, StringComparison.OrdinalIgnoreCase)) { d.Pembagian.Add(kv.Key); }
                            }
                        }
                        return d;
                    }
                }
                catch (Exception) { return null; }
            };

            k.CekCadangan = delegate (List<string> ids)
            {
                try
                {
                    using (SQLiteConnection kon = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    {
                        HashSet<string> um = KolomIdHapus(kon, "SELECT id_mesin FROM user_master");
                        HashSet<string> tm = KolomIdHapus(kon, "SELECT DISTINCT id_mesin FROM template_master");
                        HashSet<string> ada = new HashSet<string>();
                        foreach (string id in ids) { if (um.Contains(id) && tm.Contains(id)) { ada.Add(id); } }
                        return ada;
                    }
                }
                catch (Exception) { return null; }
            };

            k.Hapus = delegate (List<string> ids, bool nonaktif)
            {
                HasilHapusBatch r = new HasilHapusBatch();
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null) { r.Galat = "Gagal tersambung ke mesin."; return r; }
                    string galat;
                    r.Hasil = HapusMesinTulis.Hapus(zk, ids, HrisDeviceTool.Data.HapusMesinPilih.TahapAwalHanyaIdUji, nonaktif, k.Catat, out galat);
                    r.Galat = galat;
                }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
                if (r.Galat.Length > 0) { return r; }

                // Verifikasi dengan sambungan baru (bacaan di sambungan yang sama tidak bisa dipercaya).
                System.Threading.Thread.Sleep(2000);
                object zkVerif = null;
                try
                {
                    zkVerif = HubunganMesin.Buka(namaMesin);
                    if (zkVerif != null) { HapusMesinTulis.Verifikasi(zkVerif, r.Hasil, k.Catat); }
                    else { k.Catat("Verifikasi sambungan baru: gagal tersambung, hasil belum terverifikasi"); }
                }
                finally
                {
                    if (zkVerif != null) { try { HubunganMesin.Tutup(zkVerif); } catch (Exception) { } }
                }
                return r;
            };

            using (HapusMesinForm f = new HapusMesinForm(k)) { f.ShowDialog(this); }
        }

        void UbahNamaDiMesin()
        {
            if (!Peran.Boleh("OnUbahNamaMesin")) { return; }
            RencanaMesin rm = MesinTerpilih();
            if (rm == null) { MessageBox.Show(this, "Pilih satu mesin dulu.", "Perbarui nama di mesin"); return; }
            if (HubunganMesin.Buka == null || HubunganMesin.Tutup == null)
            {
                MessageBox.Show(this, "Fitur ini belum tersambung ke koneksi mesin aplikasi.", "Perbarui nama di mesin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string namaMesin = rm.Mesin;
            RencanaMesin dipilih = rm;
            UbahNamaKonteks k = new UbahNamaKonteks();
            k.NamaMesin = namaMesin;

            k.Catat = delegate (string s)
            {
                try { AuditLog.Kat = "sistem"; AuditLog.Tulis("Perbarui nama di mesin", s); } catch (Exception) { }
            };

            k.TarikUserDiMesin = delegate
            {
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null) { return null; }
                    List<string[]> users = Dev.ListUsers(zk, 20000);
                    if (users == null) { return null; }
                    if (users.Count == 0 && dipilih.DiMesin > 0) { return null; }
                    Dictionary<string, string> daftar = new Dictionary<string, string>();
                    foreach (string[] u in users)
                    {
                        if (u != null && u.Length > 1 && u[0] != null && u[0].Trim().Length > 0)
                        {
                            string id = u[0].Trim();
                            if (!daftar.ContainsKey(id)) { daftar[id] = (u[1] ?? "").Trim(); }
                        }
                    }
                    return daftar;
                }
                catch (Exception) { return null; }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
            };

            k.BacaMaster = delegate
            {
                try
                {
                    using (SQLiteConnection kon = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT id_mesin, nama_mesin FROM user_master WHERE status = 'dikonfirmasi'", kon))
                    using (SQLiteDataReader rd = cmd.ExecuteReader())
                    {
                        Dictionary<string, string> d = new Dictionary<string, string>();
                        while (rd.Read())
                        {
                            if (rd.IsDBNull(0)) { continue; }
                            string id = rd.GetValue(0).ToString().Trim();
                            string nm = rd.IsDBNull(1) ? "" : rd.GetValue(1).ToString().Trim();
                            if (id.Length > 0) { d[id] = nm; }
                        }
                        return d;
                    }
                }
                catch (Exception) { return null; }
            };

            k.Ubah = delegate (List<string[]> daftar, bool nonaktif)
            {
                HasilUbahBatch r = new HasilUbahBatch();
                List<BarisUbahNama> baris = new List<BarisUbahNama>();
                foreach (string[] a in daftar)
                {
                    BarisUbahNama b = new BarisUbahNama();
                    b.Id = a[0];
                    b.NamaBaru = a[1];
                    baris.Add(b);
                }
                object zk = null;
                try
                {
                    zk = HubunganMesin.Buka(namaMesin);
                    if (zk == null) { r.Galat = "Gagal tersambung ke mesin."; return r; }
                    string galat;
                    r.Hasil = UbahNamaTulis.Ubah(zk, baris, nonaktif, k.Catat, out galat);
                    r.Galat = galat;
                }
                finally
                {
                    if (zk != null) { try { HubunganMesin.Tutup(zk); } catch (Exception) { } }
                }
                if (r.Galat.Length > 0) { return r; }

                // Verifikasi dengan sambungan baru (bacaan di sambungan yang sama tidak bisa dipercaya).
                System.Threading.Thread.Sleep(2000);
                object zkVerif = null;
                try
                {
                    zkVerif = HubunganMesin.Buka(namaMesin);
                    if (zkVerif != null) { UbahNamaTulis.Verifikasi(zkVerif, r.Hasil, k.Catat); }
                    else { k.Catat("Verifikasi sambungan baru: gagal tersambung, hasil belum terverifikasi"); }
                }
                finally
                {
                    if (zkVerif != null) { try { HubunganMesin.Tutup(zkVerif); } catch (Exception) { } }
                }
                return r;
            };

            using (UbahNamaForm f = new UbahNamaForm(k)) { f.ShowDialog(this); }
        }

        static HashSet<string> KolomIdHapus(SQLiteConnection kon, string sql)
        {
            HashSet<string> h = new HashSet<string>();
            using (System.Data.SQLite.SQLiteCommand cmd = new System.Data.SQLite.SQLiteCommand(sql, kon))
            using (System.Data.SQLite.SQLiteDataReader rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    if (!rd.IsDBNull(0)) { h.Add(rd.GetValue(0).ToString().Trim()); }
                }
            }
            return h;
        }

        void IsiDetail()
        {
            gDetail.Rows.Clear();
            RencanaMesin rm = MesinTerpilih();
            if (rm == null) { lblInfo.Text = ""; return; }
            if (!rm.AdaSnapshot)
            {
                lblInfo.Text = "Belum ada snapshot untuk mesin ini. Ambil dulu lewat menu Karyawan.";
                return;
            }
            string kat = cmbKat.SelectedItem as string;
            if (kat == null || kat == SemuaKat) { kat = ""; }
            string kata = (txtCari.Text ?? "").Trim().ToLowerInvariant();
            int tampil = 0;
            foreach (RencanaBaris b in rm.Baris)
            {
                if (kat.Length > 0 && b.Kategori != kat) { continue; }
                if (kata.Length > 0 && (b.Id + " " + b.NamaMaster + " " + b.NamaMesin + " " + DeptDari(b.Id)).ToLowerInvariant().IndexOf(kata) < 0) { continue; }
                int i = gDetail.Rows.Add(b.Id, b.NamaMaster, b.NamaMesin, b.Kategori, DeptDari(b.Id));
                gDetail.Rows[i].DefaultCellStyle.BackColor = WarnaKat(b.Kategori);
                tampil++;
            }
            lblInfo.Text = "Menampilkan " + tampil + " dari " + rm.Baris.Count;
        }

        static string Csv(string s)
        {
            if (s == null) { s = ""; }
            if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) { s = "'" + s; }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        void TulisCsv(string judul, string namaDefault, string[] header, List<string[]> baris)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = judul;
                dlg.FileName = namaDefault;
                dlg.Filter = "CSV (*.csv)|*.csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) { return; }
                try
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < header.Length; i++) { if (i > 0) { sb.Append(','); } sb.Append(Csv(header[i])); }
                    sb.Append("\r\n");
                    foreach (string[] r in baris)
                    {
                        for (int i = 0; i < r.Length; i++) { if (i > 0) { sb.Append(','); } sb.Append(Csv(r[i])); }
                        sb.Append("\r\n");
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    AuditLog.Kat = "sistem";
                    AuditLog.Tulis("Penempatan ekspor rencana", judul + ": " + baris.Count + " baris");
                    MessageBox.Show("Tersimpan: " + baris.Count + " baris." + "\r\n" + dlg.FileName, "Rencana kirim");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menyimpan: " + ex.Message, "Rencana kirim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        static string Stempel()
        {
            return DateTime.Now.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture);
        }

        void EksporMesin()
        {
            RencanaMesin rm = MesinTerpilih();
            if (rm == null || !rm.AdaSnapshot) { MessageBox.Show("Pilih mesin yang sudah punya snapshot.", "Rencana kirim"); return; }
            List<string[]> baris = new List<string[]>();
            foreach (DataGridViewRow r in gDetail.Rows)
            {
                baris.Add(new string[] { rm.Mesin, Convert.ToString(r.Cells[0].Value), Convert.ToString(r.Cells[1].Value), Convert.ToString(r.Cells[2].Value), Convert.ToString(r.Cells[3].Value), Convert.ToString(r.Cells[4].Value) });
            }
            TulisCsv("Rencana kirim " + rm.Mesin, "rencana_kirim_" + rm.Mesin + "_" + Stempel() + ".csv",
                new string[] { "Mesin", "ID Finger", "Nama (master)", "Nama (mesin)", "Kategori", "Department" }, baris);
        }

        void EksporSemua()
        {
            List<string[]> baris = new List<string[]>();
            foreach (RencanaMesin rm in data)
            {
                if (!rm.AdaSnapshot) { continue; }
                foreach (RencanaBaris b in rm.Baris) { baris.Add(new string[] { rm.Mesin, b.Id, b.NamaMaster, b.NamaMesin, b.Kategori, DeptDari(b.Id) }); }
            }
            if (baris.Count == 0) { MessageBox.Show("Belum ada data untuk diekspor.", "Rencana kirim"); return; }
            TulisCsv("Rencana kirim semua mesin", "rencana_kirim_semua_" + Stempel() + ".csv",
                new string[] { "Mesin", "ID Finger", "Nama (master)", "Nama (mesin)", "Kategori", "Department" }, baris);
        }

        void EksporBelumMasuk()
        {
            if (belumMasuk.Count == 0) { MessageBox.Show("Semua ID aktif di master sudah tercakup aturan.", "Rencana kirim"); return; }
            TulisCsv("ID belum masuk aturan", "id_belum_masuk_aturan_" + Stempel() + ".csv",
                new string[] { "ID Finger", "Nama", "Department" }, belumMasuk);
        }
    }
}