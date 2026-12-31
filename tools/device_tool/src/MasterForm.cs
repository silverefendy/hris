using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Layar Master user: melihat, menyaring, mengekspor CSV, dan mengubah master (nama, konflik, nonaktif).
    // Setiap perubahan tercatat di master_log. Tidak menyentuh mesin.
    public class MasterForm : Form
    {
        static readonly string[] NamaSaring = { "Semua", "Draf", "Konflik", "Belum ada di HRIS", "Nama kosong" };

        List<BarisMaster> semua = new List<BarisMaster>();
        SaringMaster saring = SaringMaster.Semua;
        TextBox txtCari;
        RadioButton[] pilihan = new RadioButton[5];
        public static Func<Store> AmbilStore;
        DataGridView grid;
        Label lblInfo;

        public MasterForm()
        {
            Text = "Master user";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1150, 620);
            MinimumSize = new Size(1000, 420);
            Padding = new Padding(8);

            Panel baris1 = new Panel();
            baris1.Dock = DockStyle.Top;
            baris1.Height = 38;
            Label lc = new Label();
            lc.Text = "Cari";
            lc.AutoSize = true;
            lc.Location = new Point(0, 9);
            txtCari = new TextBox();
            txtCari.Location = new Point(34, 6);
            txtCari.Width = 240;
            txtCari.TextChanged += delegate { Isi(); };
            Button bBaru = Gaya.Tombol("Karyawan baru...", 140, delegate { KaryawanBaru(); });
            bBaru.BackColor = Color.FromArgb(47, 117, 181);
            bBaru.ForeColor = Color.White;
            Button bSidik = Lainnya.Tombol(
                "Pilih jari berbeda...", (EventHandler)delegate { if (Peran.Boleh("OnPilihJari")) { using (PilihJariForm f = new PilihJariForm()) { f.ShowDialog(this); } } },
                "Kelola jari (salin, pindah, hapus)...", (EventHandler)delegate { KelolaJari(); });
            Button bUbah = Lainnya.Tombol(
                "Ubah nama...", (EventHandler)delegate { UbahNama(); },
                "Konfirmasi terpilih...", (EventHandler)delegate { KonfirmasiTerpilih(); },
                "Selesaikan konflik...", (EventHandler)delegate { Selesaikan(); },
                "Nonaktifkan", (EventHandler)delegate { Nonaktifkan(); },
                "Aktifkan", (EventHandler)delegate { Aktifkan(); });
            Button bSegar = Gaya.Tombol("Refresh", 90, delegate { Muat(); });
            Button bLain = Lainnya.Tombol("Export CSV", (EventHandler)delegate { Ekspor(); });
            bSidik.Text = "Sidik jari \u25BE";
            bUbah.Text = "Ubah data \u25BE";
            Button[] tombol = { bBaru, bSidik, bUbah, bSegar, bLain };
            int[] lebar = { 140, 120, 120, 90, 90 };
            int x = 290;
            for (int i = 0; i < tombol.Length; i++)
            {
                tombol[i].Location = new Point(x, 4);
                tombol[i].Size = new Size(lebar[i], 28);
                baris1.Controls.Add(tombol[i]);
                x += lebar[i] + 8;
            }
            baris1.Controls.Add(lc);
            baris1.Controls.Add(txtCari);

            FlowLayoutPanel baris2 = new FlowLayoutPanel();
            baris2.Dock = DockStyle.Top;
            baris2.Height = 36;
            baris2.WrapContents = false;
            Label lt = new Label();
            lt.Text = "Tampilkan:";
            lt.AutoSize = true;
            lt.Margin = new Padding(0, 8, 6, 0);
            baris2.Controls.Add(lt);
            for (int i = 0; i < NamaSaring.Length; i++)
            {
                RadioButton rb = new RadioButton();
                rb.Appearance = Appearance.Button;
                rb.FlatStyle = FlatStyle.Flat;
                rb.TextAlign = ContentAlignment.MiddleCenter;
                rb.Size = new Size(150, 28);
                rb.Text = NamaSaring[i];
                rb.Checked = (i == 0);
                int nomor = i;
                Warnai(rb);
                rb.CheckedChanged += delegate
                {
                    Warnai(pilihan[nomor]);
                    if (!pilihan[nomor].Checked) return;
                    saring = (SaringMaster)nomor;
                    Isi();
                };
                pilihan[i] = rb;
                baris2.Controls.Add(rb);
            }

            lblInfo = new Label();
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 24;
            lblInfo.TextAlign = ContentAlignment.MiddleLeft;

            grid = Gaya.Tabel(new string[] { "ID", "Nama", "Privilege", "Kartu", "Dokumen HRIS", "No Induk", "Departemen", "Status", "Mesin", "Diubah", "Catatan" },
                new int[] { 60, 150, 80, 50, 110, 90, 140, 70, 55, 120, 260 });
            grid.Dock = DockStyle.Fill;
            grid.SortCompare += delegate (object o, DataGridViewSortCompareEventArgs e)
            {
                if (e.Column.Index == 0)
                {
                    e.SortResult = DaftarMaster.BandingId(Convert.ToString(e.CellValue1), Convert.ToString(e.CellValue2));
                    e.Handled = true;
                }
            };

            grid.MultiSelect = true;
            ContextMenuStrip klikKanan = new ContextMenuStrip();
            klikKanan.Items.Add("Kelola jari...", null, delegate { KelolaJari(); });
            klikKanan.Items.Add("Ubah nama...", null, delegate { UbahNama(); });
            klikKanan.Items.Add("Selesaikan konflik...", null, delegate { Selesaikan(); });
            klikKanan.Items.Add("Nonaktifkan", null, delegate { Nonaktifkan(); });
            klikKanan.Items.Add("Aktifkan", null, delegate { Aktifkan(); });
            grid.CellMouseDown += delegate (object o, DataGridViewCellMouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right || e.RowIndex < 0 || e.ColumnIndex < 0) { return; }
                grid.ClearSelection();
                grid.CurrentCell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
                grid.CurrentCell.Selected = true;
                klikKanan.Show(Cursor.Position);
            };
            Controls.Add(grid);
            Controls.Add(lblInfo);
            Controls.Add(baris2);
            
            Controls.Add(baris1);

            Shown += delegate { Muat(); };
        }

        static void Warnai(RadioButton rb)
        {
            Color gelap = Color.FromArgb(47, 117, 181);
            rb.BackColor = rb.Checked ? gelap : Color.White;
            rb.ForeColor = rb.Checked ? Color.White : Color.Black;
            rb.FlatAppearance.CheckedBackColor = gelap;
        }

        static string Pengguna()
        {
            return Environment.UserName + "@" + Environment.MachineName;
        }

        void Muat()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                if (!File.Exists(berkas)) { semua = new List<BarisMaster>(); }
                else
                {
                    using (SQLiteConnection c = HdtDatabase.Buka(berkas)) { semua = DaftarMaster.Muat(c); }
                }
                int[] n = new int[5];
                foreach (BarisMaster b in semua)
                {
                    for (int i = 0; i < 5; i++) { if (DaftarMaster.Cocok(b, (SaringMaster)i, "")) n[i]++; }
                }
                for (int i = 0; i < 5; i++) { pilihan[i].Text = NamaSaring[i] + " (" + n[i] + ")"; }
                Isi();
            }
            catch (Exception ex)
            {
                lblInfo.Text = "Gagal memuat master user: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        void Isi()
        {
            grid.SuspendLayout();
            DataGridViewColumn urut = grid.SortedColumn;
            ListSortDirection arah = grid.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            if (urut != null)
            {
                urut.SortMode = DataGridViewColumnSortMode.NotSortable;
                urut.SortMode = DataGridViewColumnSortMode.Automatic;
            }
            grid.Rows.Clear();
            List<DataGridViewRow> baris = new List<DataGridViewRow>();
            foreach (BarisMaster b in semua)
            {
                if (!DaftarMaster.Cocok(b, saring, txtCari.Text)) continue;
                DataGridViewRow r = new DataGridViewRow();
                r.CreateCells(grid, b.Id, b.Nama, DaftarMaster.NamaPrivilege(b.Privilege), b.Kartu.Length > 0 ? "Ada" : "-",
                    b.Dokumen, b.NoInduk, b.Department, b.Status, b.JumlahMesin, b.Diubah, b.Catatan);
                r.Tag = b;
                if (b.Status == "konflik") { r.Cells[7].Style.BackColor = Gaya.Oranye; r.Cells[10].Style.BackColor = Gaya.Oranye; }
                baris.Add(r);
            }
            grid.Rows.AddRange(baris.ToArray());
            if (urut != null) grid.Sort(urut, arah);
            grid.ResumeLayout();
            grid.ClearSelection();
            lblInfo.Text = semua.Count == 0
                ? "Belum ada master user."
                : "Menampilkan " + grid.Rows.Count + " dari " + semua.Count + " ID.   Pilih satu baris, lalu klik kanan untuk mengubah.";
        }

        BarisMaster Terpilih()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.Tag == null)
            {
                MessageBox.Show("Pilih satu baris dulu.", "Master user");
                return null;
            }
            return (BarisMaster)grid.CurrentRow.Tag;
        }

        void KelolaJari()
        {
            if (!Peran.Boleh("OnPilihJari")) return;
            string id = "";
            if (grid.SelectedCells.Count > 0 && grid.CurrentRow != null && grid.CurrentRow.Tag != null) { id = ((BarisMaster)grid.CurrentRow.Tag).Id; }
            using (SalinJariForm f = new SalinJariForm(id)) { f.ShowDialog(this); }
        }

        void PilihId(string id)
        {
            foreach (DataGridViewRow r in grid.Rows)
            {
                BarisMaster b = r.Tag as BarisMaster;
                if (b != null && b.Id == id)
                {
                    grid.ClearSelection();
                    grid.CurrentCell = r.Cells[0];
                    r.Selected = true;
                    return;
                }
            }
        }

        // Menjalankan satu aksi ubah pada database lokal, lalu memuat ulang dan memilih baris yang sama.
        void Jalankan(string id, Func<SQLiteConnection, string> aksi, string namaAksi)
        {
            string pesan;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    pesan = aksi(c);
                }
            }
            catch (Exception ex)
            {
                pesan = "Gagal: " + ex.Message;
            }
            if (pesan.Length > 0)
            {
                MessageBox.Show(pesan, "Master user", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AuditLog.Kat = "sistem";
            AuditLog.Tulis("Master user " + namaAksi, id);
            Muat();
            PilihId(id);
        }

        void UbahNama()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            BarisMaster b = Terpilih();
            if (b == null) return;
            string baru = MasterDialog.TanyaNama(this, b.Id, b.Nama);
            if (baru == null) return;
            Jalankan(b.Id, delegate (SQLiteConnection c) { return MasterUbah.UbahNama(c, b.Id, baru, Pengguna(), Peran.NamaAktif); }, "ubah nama");
        }

        void Selesaikan()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            BarisMaster b = Terpilih();
            if (b == null) return;
            if (b.Status == "nonaktif")
            {
                MessageBox.Show("Baris nonaktif. Aktifkan dulu.", "Master user");
                return;
            }
            List<MesinMaster> rincian;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault())) { rincian = MasterUbah.RincianMesin(c, b.Id); }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca rincian mesin: " + ex.Message, "Master user", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string nama;
            int priv;
            string namaHris = NamaHris(b.Id);
            if (!MasterDialog.Konflik(this, b.Id, rincian, b.Nama, b.Privilege, namaHris, out nama, out priv)) return;
            if (priv > 0 && !Peran.Boleh("OnKonfirmasiPrivilege")) return;
            Jalankan(b.Id, delegate (SQLiteConnection c) { return MasterUbah.Selesaikan(c, b.Id, nama, priv, Pengguna(), Peran.NamaAktif); }, "selesaikan konflik");
        }

        // Nama dari salinan HRIS (karyawan_hris) bila id_finger ini tepat satu dokumen; selain itu kosong.
        string NamaHris(string id)
        {
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                using (SQLiteCommand cmd = new SQLiteCommand("SELECT nama FROM karyawan_hris WHERE TRIM(id_finger) = @i", c))
                {
                    cmd.Parameters.AddWithValue("@i", id);
                    List<string> daftar = new List<string>();
                    using (SQLiteDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            if (r.IsDBNull(0)) { continue; }
                            string n = string.Join(" ", Convert.ToString(r.GetValue(0)).Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
                            if (n.Length > 0) { daftar.Add(n); }
                        }
                    }
                    return daftar.Count == 1 ? daftar[0] : "";
                }
            }
            catch (Exception) { return ""; }
        }

        void KonfirmasiTerpilih()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            HashSet<DataGridViewRow> baris = new HashSet<DataGridViewRow>();
            foreach (DataGridViewCell sel in grid.SelectedCells) { baris.Add(sel.OwningRow); }
            List<string> ids = new List<string>();
            foreach (DataGridViewRow r in baris)
            {
                BarisMaster b = r.Tag as BarisMaster;
                if (b != null) { ids.Add(b.Id); }
            }
            if (ids.Count == 0) { MessageBox.Show(this, "Pilih satu baris atau lebih dulu (Ctrl atau Shift untuk banyak baris).", "Konfirmasi terpilih"); return; }
            if (ids.Count > MasterUbah.MaksKonfirmasi)
            {
                MessageBox.Show(this, "Terlalu banyak: " + ids.Count + " baris (maksimum " + MasterUbah.MaksKonfirmasi + " per klik).", "Konfirmasi terpilih", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult tanya = MessageBox.Show(this,
                "Konfirmasi " + ids.Count + " ID dengan nama dan privilege master apa adanya?\r\nNama tidak diubah. Hanya status draf atau manual dengan privilege User yang diproses.",
                "Konfirmasi terpilih", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (tanya != DialogResult.Yes) return;

            int berhasil = 0;
            List<string> dilewati = new List<string>();
            string galat;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    galat = MasterUbah.KonfirmasiBanyak(c, ids, Pengguna(), Peran.NamaAktif, dilewati, out berhasil);
                }
            }
            catch (Exception ex) { galat = "Galat: " + ex.Message; }
            try { AuditLog.Kat = "sistem"; AuditLog.Tulis("Master user konfirmasi terpilih", ids.Count + " dipilih, " + berhasil + " berhasil, " + dilewati.Count + " dilewati"); } catch (Exception) { }
            Muat();
            if (galat.Length > 0) { MessageBox.Show(this, galat, "Konfirmasi terpilih", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            string ringkas = "Berhasil dikonfirmasi: " + berhasil + ". Dilewati: " + dilewati.Count + ".";
            int tampil = 0;
            foreach (string d in dilewati) { if (tampil >= 12) break; ringkas += "\r\n" + d; tampil++; }
            MessageBox.Show(this, ringkas, "Konfirmasi terpilih", MessageBoxButtons.OK, dilewati.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void Nonaktifkan()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            BarisMaster b = Terpilih();
            if (b == null) return;
            if (MessageBox.Show("Nonaktifkan master ID " + b.Id + "?\r\n\r\nBaris tidak dihapus dan bisa diaktifkan kembali.", "Master user",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Jalankan(b.Id, delegate (SQLiteConnection c) { return MasterUbah.Nonaktifkan(c, b.Id, Pengguna(), Peran.NamaAktif); }, "nonaktifkan");
        }

        void Aktifkan()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            BarisMaster b = Terpilih();
            if (b == null) return;
            Jalankan(b.Id, delegate (SQLiteConnection c) { return MasterUbah.Aktifkan(c, b.Id, Pengguna(), Peran.NamaAktif); }, "aktifkan");
        }

        void KaryawanBaru()
        {
            if (!Peran.Boleh("OnUbahMaster")) return;
            long terbesarServer = 0;
            string sumberId = "lokal";
            Store stAktif = AmbilStore != null ? AmbilStore() : null;
            if (stAktif != null)
            {
                string siteSrv;
                string pesanSrv;
                Cursor = Cursors.WaitCursor;
                bool srvOk = IdServer.Ambil(stAktif, out terbesarServer, out siteSrv, out pesanSrv);
                Cursor = Cursors.Default;
                if (srvOk)
                {
                    sumberId = "server " + siteSrv + " + lokal";
                }
                else
                {
                    terbesarServer = 0;
                    if (MessageBox.Show("Server tidak dapat dihubungi:\r\n" + pesanSrv + "\r\n\r\nNomor hanya akan dihitung dari database lokal PC ini. Server tidak memesan nomor, jadi jangan lanjut bila ada PC lain yang juga mendaftarkan karyawan.\r\n\r\nLanjut dengan nomor lokal?",
                        "Karyawan baru", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                }
            }
            List<string[]> dept;
            string usulan;
            string pesan;
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    dept = MasterBaru.DaftarDepartment(c);
                    usulan = MasterBaru.IdBerikutnya(c, terbesarServer, out pesan);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca database: " + ex.Message, "Karyawan baru", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (usulan.Length == 0)
            {
                MessageBox.Show(pesan, "Karyawan baru", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string nama;
            string induk;
            string dep;
            if (!MasterDialog.KaryawanBaru(this, usulan + "   [" + sumberId + "]", dept, out nama, out induk, out dep)) return;
            string idBaru = "";
            Jalankan(usulan, delegate (SQLiteConnection c)
            {
                string hasil = MasterBaru.Buat(c, nama, induk, dep, Pengguna(), Peran.NamaAktif, terbesarServer, out idBaru);
                return hasil;
            }, "karyawan baru");
            if (idBaru.Length > 0)
            {
                MessageBox.Show("Karyawan baru dibuat dengan ID " + idBaru + ".\r\n\r\nBelum ada di mesin dan belum ada di HRIS.", "Karyawan baru");
                PilihId(idBaru);
            }
        }

        void Ekspor()
        {
            if (!Peran.Boleh("OnEksporMaster")) return;
            List<BarisMaster> tampil = new List<BarisMaster>();
            foreach (DataGridViewRow r in grid.Rows) tampil.Add((BarisMaster)r.Tag);
            if (tampil.Count == 0) { MessageBox.Show("Tidak ada baris untuk diekspor.", "Export CSV"); return; }
            if (MessageBox.Show("Berkas CSV berisi data pribadi karyawan (tanpa nomor kartu dan tanpa sidik jari). Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Export CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Ekspor master user";
                dlg.Filter = "CSV (*.csv)|*.csv";
                dlg.FileName = "master_user_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, DaftarMaster.Csv(tampil), new UTF8Encoding(true));
                    AuditLog.Kat = "sistem";
                    AuditLog.Tulis("Ekspor master user", tampil.Count + " baris");
                    MessageBox.Show("Selesai:\r\n" + dlg.FileName, "Export CSV");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menyimpan: " + ex.Message, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}