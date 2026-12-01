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
    // Layar Master user: hanya melihat dan ekspor CSV. Tidak mengubah database dan tidak menyentuh mesin.
    public class MasterForm : Form
    {
        static readonly string[] NamaSaring = { "Semua", "Draf", "Konflik", "Belum ada di HRIS", "Nama kosong" };

        List<BarisMaster> semua = new List<BarisMaster>();
        SaringMaster saring = SaringMaster.Semua;
        TextBox txtCari;
        RadioButton[] pilihan = new RadioButton[5];
        DataGridView grid;
        Label lblInfo;

        public MasterForm()
        {
            Text = "Master user (hanya melihat)";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1100, 620);
            MinimumSize = new Size(820, 420);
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
            FlowLayoutPanel kanan = new FlowLayoutPanel();
            kanan.Dock = DockStyle.Right;
            kanan.FlowDirection = FlowDirection.RightToLeft;
            kanan.WrapContents = false;
            kanan.Width = 260;
            kanan.Controls.Add(Gaya.Tombol("Ekspor CSV", 100, delegate { Ekspor(); }));
            kanan.Controls.Add(Gaya.Tombol("Muat ulang", 100, delegate { Muat(); }));
            baris1.Controls.Add(lc);
            baris1.Controls.Add(txtCari);
            baris1.Controls.Add(kanan);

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

            grid = Gaya.Tabel(new string[] { "ID", "Nama", "Privilege", "Kartu", "Dokumen HRIS", "Status", "Jml mesin", "Diubah", "Catatan" },
                new int[] { 60, 150, 80, 50, 110, 70, 55, 120, 260 });
            grid.Dock = DockStyle.Fill;
            grid.SortCompare += delegate (object o, DataGridViewSortCompareEventArgs e)
            {
                if (e.Column.Index == 0)
                {
                    e.SortResult = DaftarMaster.BandingId(Convert.ToString(e.CellValue1), Convert.ToString(e.CellValue2));
                    e.Handled = true;
                }
            };

            Controls.Add(grid);
            Controls.Add(lblInfo);
            Controls.Add(baris2);
            Controls.Add(baris1);

            Shown += delegate { Muat(); };
        }

        static void Warnai(RadioButton rb)
        {
            Color gelap = Color.FromArgb(27, 36, 48);
            rb.BackColor = rb.Checked ? gelap : Color.White;
            rb.ForeColor = rb.Checked ? Color.White : Color.Black;
            rb.FlatAppearance.CheckedBackColor = gelap;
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
                    b.Dokumen, b.Status, b.JumlahMesin, b.Diubah, b.Catatan);
                r.Tag = b;
                if (b.Status == "konflik") { r.Cells[5].Style.BackColor = Gaya.Oranye; r.Cells[8].Style.BackColor = Gaya.Oranye; }
                baris.Add(r);
            }
            grid.Rows.AddRange(baris.ToArray());
            if (urut != null) grid.Sort(urut, arah);
            grid.ResumeLayout();
            grid.ClearSelection();
            lblInfo.Text = semua.Count == 0
                ? "Belum ada master user."
                : "Menampilkan " + grid.Rows.Count + " dari " + semua.Count + " ID.   Layar ini hanya untuk melihat; perubahan belum tersedia.";
        }

        void Ekspor()
        {
            if (!Peran.Boleh("OnEksporMaster")) return;
            List<BarisMaster> tampil = new List<BarisMaster>();
            foreach (DataGridViewRow r in grid.Rows) tampil.Add((BarisMaster)r.Tag);
            if (tampil.Count == 0) { MessageBox.Show("Tidak ada baris untuk diekspor.", "Ekspor CSV"); return; }
            if (MessageBox.Show("Berkas CSV berisi data pribadi karyawan (tanpa nomor kartu dan tanpa sidik jari). Simpan di tempat yang aman.\r\n\r\nLanjutkan?",
                "Ekspor CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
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
                    MessageBox.Show("Selesai:\r\n" + dlg.FileName, "Ekspor CSV");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menyimpan: " + ex.Message, "Ekspor CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}