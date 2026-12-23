using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class DeptKaryawanForm : Form
    {
        const string Judul = "Department karyawan";
        Store st;
        DataGridView g;
        ComboBox cmbTampil, cmbDept;
        TextBox txtCari, txtCariDept;
List<string[]> pilihan = new List<string[]>(); // department yang lolos pencarian
        Label lblInfo;
        List<DkBaris> semua = new List<DkBaris>();
        List<string[]> dept = new List<string[]>(); // kode, nama tampil

        public DeptKaryawanForm(Store st)
        {
            this.st = st;
            Text = Judul;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1180, 640);
            MinimizeBox = false;
            Padding = new Padding(8);

            FlowLayoutPanel atas = Baris();
            atas.Controls.Add(Gaya.Tombol("Tarik dan cek", 130, delegate { TarikCek(); }));
            atas.Controls.Add(Teks("Tampilkan"));
            cmbTampil = new ComboBox();
            cmbTampil.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTampil.Width = 180;
            cmbTampil.Items.AddRange(new object[] { "Perlu tindakan", "Semua", DeptKaryawan.Beda, DeptKaryawan.Kosong, DeptKaryawan.IsiHris, DeptKaryawan.TidakAda });
            cmbTampil.SelectedIndex = 0;
            cmbTampil.SelectedIndexChanged += delegate { Isi(); };
            atas.Controls.Add(cmbTampil);
            atas.Controls.Add(Teks("Cari"));
            txtCari = new TextBox();
            txtCari.Width = 200;
            txtCari.TextChanged += delegate { Isi(); };
            atas.Controls.Add(txtCari);

            FlowLayoutPanel kedua = Baris();
            kedua.Controls.Add(Teks("Isi untuk baris terpilih"));
            cmbDept = new ComboBox();
            cmbDept.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDept.Width = 300;
            kedua.Controls.Add(cmbDept);
            kedua.Controls.Add(Gaya.Tombol("Isi department", 130, delegate { IsiDept(); }));
kedua.Controls.Add(Teks("Cari department"));
txtCariDept = new TextBox();
txtCariDept.Width = 200;
txtCariDept.Margin = new Padding(3, 6, 12, 0);
txtCariDept.TextChanged += delegate { IsiPilihanDept(); };
kedua.Controls.Add(txtCariDept);

            FlowLayoutPanel ketiga = Baris();
            ketiga.Controls.Add(Gaya.Tombol("Terpilih: HRIS", 140, delegate { Pilih(DeptKaryawan.PakaiHris, false); }));
            ketiga.Controls.Add(Gaya.Tombol("Terpilih: Device Tool", 170, delegate { Pilih(DeptKaryawan.PakaiAlat, false); }));
            ketiga.Controls.Add(Gaya.Tombol("Semua yang beda: HRIS", 190, delegate { Pilih(DeptKaryawan.PakaiHris, true); }));
            ketiga.Controls.Add(Gaya.Tombol("Semua yang beda: Device Tool", 230, delegate { Pilih(DeptKaryawan.PakaiAlat, true); }));
            ketiga.Controls.Add(Gaya.Tombol("Terapkan pilihan...", 160, delegate { Terapkan(); }));

            lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 26;
            lblInfo.TextAlign = ContentAlignment.MiddleLeft;

            g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = true;
            g.BackgroundColor = Color.White;
            Kolom("ID", 80);
            Kolom("Nama", 220);
            Kolom("Di HRIS", 230);
            Kolom("Di Device Tool", 230);
            Kolom("Status", 150);
            Kolom("Pakai", 100);
            Kolom("Hasil", 300);

            Controls.Add(g);
            Controls.Add(lblInfo);
            Controls.Add(ketiga);
            Controls.Add(kedua);
            Controls.Add(atas);
            Muat();
        }

        static FlowLayoutPanel Baris()
        {
            FlowLayoutPanel p = new FlowLayoutPanel();
            p.Dock = DockStyle.Top;
            p.Height = 40;
            p.WrapContents = false;
            return p;
        }

        static Label Teks(string s)
        {
            Label l = new Label();
            l.Text = s;
            l.AutoSize = true;
            l.Margin = new Padding(8, 9, 3, 0);
            return l;
        }

        void Kolom(string judul, int lebar)
        {
            int i = g.Columns.Add("k" + g.Columns.Count, judul);
            g.Columns[i].Width = lebar;
        }

        static string Pengguna()
        {
            return Environment.UserName + "@" + Environment.MachineName + " (" + Peran.NamaAktif + ")";
        }

        static SQLiteConnection Buka()
        {
            return HdtDatabase.Buka(HdtDatabase.BerkasDefault());
        }

        string Tampil(string kode)
        {
            foreach (string[] d in dept) { if (d[0] == kode) { return d[1]; } }
            return kode;
        }

        void Muat()
        {
            try
            {
                using (SQLiteConnection c = Buka())
                {
                    dept = new List<string[]>();
                    using (SQLiteCommand q = new SQLiteCommand("SELECT nama, COALESCE(NULLIF(nama_tampil, ''), nama) || ' [' || COALESCE(company, '') || ']' "
                        + "FROM department_hris WHERE COALESCE(is_group, 0) = 0 AND COALESCE(aktif, 1) <> 0 ORDER BY 2", c))
                    using (SQLiteDataReader r = q.ExecuteReader())
                    {
                        while (r.Read()) { dept.Add(new string[] { r.GetString(0), r.GetString(1) }); }
                    }
                    semua = DeptKaryawan.Baca(c);
                }
                IsiPilihanDept();
                
            }
            catch (Exception ex)
            {
                semua = new List<DkBaris>();
                MessageBox.Show(this, "Gagal membaca database lokal: " + ex.Message, Judul);
            }
            Isi();
        }

        // Semua kata harus ada di nama, kode, atau company department.
static bool Cocok(string teks, string kata)
{
    foreach (string k in kata.ToLowerInvariant().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (teks.ToLowerInvariant().IndexOf(k, StringComparison.Ordinal) < 0) { return false; }
    }
    return true;
}

void IsiPilihanDept()
{
    pilihan = new List<string[]>();
    cmbDept.Items.Clear();
    foreach (string[] d in dept)
    {
        if (!Cocok(d[1] + " " + d[0], txtCariDept.Text)) { continue; }
        pilihan.Add(d);
        cmbDept.Items.Add(d[1]);
    }
    // Terpilih otomatis hanya bila sedang mencari, supaya tidak salah isi.
    if (pilihan.Count > 0 && txtCariDept.Text.Trim().Length > 0) { cmbDept.SelectedIndex = 0; }
}

void Isi()
        {
            string tampil = Convert.ToString(cmbTampil.SelectedItem);
            string kata = (txtCari.Text ?? "").Trim();
            g.SuspendLayout();
            g.Rows.Clear();
            foreach (DkBaris b in semua)
            {
                if (tampil == "Perlu tindakan") { if (b.Status == DeptKaryawan.TidakAda || (b.Status == DeptKaryawan.Sama && b.Hasil.Length == 0)) { continue; } }
                else if (tampil != "Semua" && b.Status != tampil) { continue; }
                if (kata.Length > 0 && !Cocok(b.Id + " " + b.Nama + " " + Tampil(b.Hris) + " " + Tampil(b.Alat) + " " + b.Status + " " + b.Pakai + " " + b.Hasil, kata)) { continue; }
                int i = g.Rows.Add(new object[] { b.Id, b.Nama, Tampil(b.Hris), Tampil(b.Alat), b.Status, b.Pakai, b.Hasil });
                g.Rows[i].Tag = b;
                if (b.Status == DeptKaryawan.Beda) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 242, 204); }
                else if (b.Status == DeptKaryawan.IsiHris) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(226, 240, 217); }
                else if (b.Status == DeptKaryawan.TidakAda) { g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(248, 215, 218); }
            }
            g.ResumeLayout();
            int beda = 0, isi = 0, kosong = 0, tidak = 0;
            foreach (DkBaris b in semua)
            {
                if (b.Status == DeptKaryawan.Beda) { beda++; }
                else if (b.Status == DeptKaryawan.IsiHris) { isi++; }
                else if (b.Status == DeptKaryawan.Kosong) { kosong++; }
                else if (b.Status == DeptKaryawan.TidakAda) { tidak++; }
            }
            lblInfo.Text = "Beda: " + beda + "   HRIS kosong: " + isi + "   Belum ada department: " + kosong
                + "   Tidak ada di HRIS (atau nonaktif / ID ganda): " + tidak + "   Total: " + semua.Count;
        }

        void TarikCek()
        {
            if (SalinKaryawan.Jalankan(this, st)) { Muat(); }
        }

        List<DkBaris> Terpilih()
        {
            List<DkBaris> t = new List<DkBaris>();
            foreach (DataGridViewRow r in g.SelectedRows) { DkBaris b = r.Tag as DkBaris; if (b != null) { t.Add(b); } }
            return t;
        }

        void IsiDept()
        {
            List<DkBaris> t = Terpilih();
            if (t.Count == 0 || cmbDept.SelectedIndex < 0) { MessageBox.Show(this, "Pilih baris dan department dulu.", Judul); return; }
            string kode = pilihan[cmbDept.SelectedIndex][0];
            if (MessageBox.Show(this, "Isi \"" + Tampil(kode) + "\" untuk " + t.Count + " karyawan?\r\nBelum dikirim ke HRIS.", Judul, MessageBoxButtons.YesNo) != DialogResult.Yes) { return; }
            try
            {
                using (SQLiteConnection c = Buka())
                {
                    foreach (DkBaris b in t)
                    {
                        DeptKaryawan.SetLokal(c, b.Id, kode == b.Hris ? "" : kode, Pengguna(), Peran.NamaAktif, "isi department");
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal menyimpan: " + ex.Message, Judul); }
            Muat();
        }

        void Pilih(string sumber, bool semuaBeda)
        {
            List<DkBaris> t = semuaBeda ? semua : Terpilih();
            foreach (DkBaris b in t)
            {
                // Kosong tidak pernah menimpa isian di sisi lain.
                if (b.Status == DeptKaryawan.Beda) { b.Pakai = sumber; }
                else if (!semuaBeda && b.Status == DeptKaryawan.IsiHris) { b.Pakai = sumber == DeptKaryawan.PakaiAlat ? sumber : ""; }
            }
            Isi();
        }

        void Terapkan()
        {
            List<DkBaris> keAlat = new List<DkBaris>();
            List<DkBaris> keHris = new List<DkBaris>();
            foreach (DkBaris b in semua)
            {
                if (b.Pakai == DeptKaryawan.PakaiHris) { keAlat.Add(b); }
                else if (b.Pakai == DeptKaryawan.PakaiAlat) { keHris.Add(b); }
            }
            if (keAlat.Count + keHris.Count == 0) { MessageBox.Show(this, "Belum ada baris yang dipilih.", Judul); return; }
            try
            {
                Cursor = Cursors.WaitCursor;
                int lolos = 0;
                if (keHris.Count > 0)
                {
                    string galat = DeptKaryawan.Kirim(st, keHris, true, Pengguna());
                    if (galat.Length > 0) { MessageBox.Show(this, galat, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    foreach (DkBaris b in keHris) { if (b.Hasil.StartsWith("akan_diubah|") || b.Hasil.StartsWith("sama|")) { lolos++; } }
                }
                StringBuilder sb = new StringBuilder();
                sb.Append("Pakai HRIS (nilai di Device Tool diganti): " + keAlat.Count);
                sb.Append("\r\nKirim ke HRIS: " + lolos + " lolos cek, " + (keHris.Count - lolos) + " ditolak (lihat kolom Hasil).");
                sb.Append("\r\n\r\nPerubahan department memengaruhi perhitungan gaji. Lanjutkan?");
                Cursor = Cursors.Default;
                Isi();
                if (MessageBox.Show(this, sb.ToString(), Judul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
                Cursor = Cursors.WaitCursor;

                using (SQLiteConnection c = Buka())
                {
                    foreach (DkBaris b in keAlat)
                    {
                        DeptKaryawan.SetLokal(c, b.Id, "", Pengguna(), Peran.NamaAktif, "pakai HRIS");
                    }
                }
                Dictionary<string, string> hasil = new Dictionary<string, string>();
                if (keHris.Count > 0)
                {
                    string galat = DeptKaryawan.Kirim(st, keHris, false, Pengguna());
                    using (SQLiteConnection c = Buka())
                    {
                        foreach (DkBaris b in keHris)
                        {
                            if (b.Hasil.Length == 0) { continue; }
                            hasil[b.Id] = b.Hasil.Replace("|", ": ");
                            if (b.Hasil.StartsWith("diubah|") || b.Hasil.StartsWith("sama|"))
                            {
                                DeptKaryawan.SetSalinanHris(c, b.Dokumen, b.Alat);
                                DeptKaryawan.SetLokal(c, b.Id, "", Pengguna(), Peran.NamaAktif, "terkirim ke HRIS");
                                AuditLog.Tulis(Judul, "kirim " + b.Id + " " + b.Hris + " menjadi " + b.Alat);
                            }
                        }
                    }
                    if (galat.Length > 0) { MessageBox.Show(this, galat + "\r\nSebagian mungkin sudah terkirim. Tarik dan cek ulang.", Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
                Muat();
                foreach (DkBaris b in semua) { string h; if (hasil.TryGetValue(b.Id, out h)) { b.Hasil = h; } }
                Isi();
            }
            catch (Exception ex) { MessageBox.Show(this, "Gagal: " + ex.Message, Judul, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { Cursor = Cursors.Default; }
        }
    }
}