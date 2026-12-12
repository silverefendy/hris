using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Dialog kecil untuk layar Master user.
    public static class MasterDialog
    {
        // Mengembalikan nama baru, atau null bila dibatalkan.
        public static string TanyaNama(IWin32Window pemilik, string id, string awal)
        {
            using (Form f = new Form())
            {
                f.Text = "Ubah nama";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(420, 120);
                Label l = new Label();
                l.Text = "Nama untuk ID " + id + ":";
                l.Location = new Point(12, 12);
                l.AutoSize = true;
                TextBox t = new TextBox();
                t.Location = new Point(12, 36);
                t.Width = 396;
                t.MaxLength = MasterUbah.MaksNama;
                t.Text = awal;
                Button ok = new Button();
                ok.Text = "Simpan";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(228, 78);
                ok.Size = new Size(85, 28);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(323, 78);
                batal.Size = new Size(85, 28);
                f.Controls.Add(l);
                f.Controls.Add(t);
                f.Controls.Add(ok);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(pemilik) != DialogResult.OK) { return null; }
                return t.Text;
            }
        }

        // Dialog karyawan baru. ID otomatis (tidak bisa diubah). False bila dibatalkan.
        public static bool KaryawanBaru(IWin32Window pemilik, string idUsulan, List<string[]> department, out string nama, out string noInduk, out string namaDepartment)
        {
            nama = "";
            noInduk = "";
            namaDepartment = "";
            using (Form f = new Form())
            {
                f.Text = "Karyawan baru";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(480, 300);

                Label l0 = new Label();
                l0.Text = "ID otomatis: " + idUsulan;
                l0.Location = new Point(12, 12);
                l0.Size = new Size(456, 20);
                l0.Font = new Font(f.Font, FontStyle.Bold);

                Label l1 = new Label();
                l1.Text = "Nama:";
                l1.Location = new Point(12, 46);
                l1.AutoSize = true;
                TextBox tn = new TextBox();
                tn.Location = new Point(12, 66);
                tn.Width = 456;
                tn.MaxLength = MasterUbah.MaksNama;

                Label l2 = new Label();
                l2.Text = "No Induk (boleh kosong, diisi manual):";
                l2.Location = new Point(12, 100);
                l2.AutoSize = true;
                TextBox ti = new TextBox();
                ti.Location = new Point(12, 120);
                ti.Width = 250;
                ti.MaxLength = 40;

                Label l3 = new Label();
                l3.Text = "Department (boleh kosong, dilengkapi nanti):";
                l3.Location = new Point(12, 154);
                l3.AutoSize = true;
                ComboBox cd = new ComboBox();
                cd.DropDownStyle = ComboBoxStyle.DropDownList;
                cd.Location = new Point(12, 174);
                cd.Width = 456;
                cd.Items.Add("(belum dipilih)");
                foreach (string[] d in department) { cd.Items.Add(d[1]); }
                cd.SelectedIndex = 0;

                Label l4 = new Label();
                l4.Text = "ID = ID mesin; nomor final ditetapkan saat disimpan. Baris baru berstatus manual dan belum ada di mesin maupun di HRIS.";
                l4.Location = new Point(12, 212);
                l4.Size = new Size(456, 36);
                l4.ForeColor = Color.FromArgb(160, 60, 0);

                Button ok = new Button();
                ok.Text = "Simpan";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(288, 254);
                ok.Size = new Size(85, 30);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(383, 254);
                batal.Size = new Size(85, 30);

                f.Controls.Add(l0);
                f.Controls.Add(l1);
                f.Controls.Add(tn);
                f.Controls.Add(l2);
                f.Controls.Add(ti);
                f.Controls.Add(l3);
                f.Controls.Add(cd);
                f.Controls.Add(l4);
                f.Controls.Add(ok);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(pemilik) != DialogResult.OK) { return false; }
                nama = tn.Text;
                noInduk = ti.Text;
                namaDepartment = cd.SelectedIndex > 0 ? department[cd.SelectedIndex - 1][0] : "";
                return true;
            }
        }

        static int AwalPrivilege(int? p)
        {
            if (p.HasValue && p.Value >= 0 && p.Value <= 3) { return p.Value; }
            return 0;
        }

        // Menampilkan nilai per mesin lalu meminta nama dan privilege yang dipakai. False bila dibatalkan.
        public static bool Konflik(IWin32Window pemilik, string id, List<MesinMaster> rincian, string namaAwal, int? privAwal, out string nama, out int privilege)
        {
            return Konflik(pemilik, id, rincian, namaAwal, privAwal, "", out nama, out privilege);
        }

        // namaHris: nama dari salinan HRIS (boleh kosong). Hanya menjadi pilihan, tidak mengubah nilai bawaan.
        public static bool Konflik(IWin32Window pemilik, string id, List<MesinMaster> rincian, string namaAwal, int? privAwal, string namaHris, out string nama, out int privilege)
        {
            nama = "";
            privilege = 0;
            using (Form f = new Form())
            {
                f.Text = "Selesaikan konflik - ID " + id;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(620, 440);

                Label l1 = new Label();
                l1.Text = "Nilai pada tiap mesin (dari snapshot user mesin):";
                l1.Location = new Point(12, 10);
                l1.AutoSize = true;

                DataGridView g = Gaya.Tabel(new string[] { "Mesin", "Nama di mesin", "Privilege" }, new int[] { 120, 260, 120 });
                g.Location = new Point(12, 32);
                g.Size = new Size(596, 190);
                foreach (MesinMaster m in rincian)
                {
                    g.Rows.Add(m.Mesin, m.Nama, DaftarMaster.NamaPrivilege(m.Privilege));
                }
                g.ClearSelection();

                Label l2 = new Label();
                l2.Text = "Nama yang dipakai (boleh diketik sendiri):";
                l2.Location = new Point(12, 236);
                l2.AutoSize = true;
                ComboBox cn = new ComboBox();
                cn.DropDownStyle = ComboBoxStyle.DropDown;
                cn.Location = new Point(12, 258);
                cn.Width = 596;
                cn.MaxLength = MasterUbah.MaksNama;
                List<string> unik = new List<string>();
                if (!string.IsNullOrEmpty(namaAwal)) { unik.Add(namaAwal); }
                foreach (MesinMaster m in rincian)
                {
                    if (m.Nama.Length > 0 && !unik.Contains(m.Nama)) { unik.Add(m.Nama); }
                }
                if (!string.IsNullOrEmpty(namaHris) && !unik.Contains(namaHris)) { unik.Insert(0, namaHris); }
                foreach (string s in unik) { cn.Items.Add(s); }
                cn.Text = namaAwal;

                Label l3 = new Label();
                l3.Text = "Privilege yang dipakai:";
                l3.Location = new Point(12, 296);
                l3.AutoSize = true;
                ComboBox cp = new ComboBox();
                cp.DropDownStyle = ComboBoxStyle.DropDownList;
                cp.Location = new Point(12, 318);
                cp.Width = 250;
                cp.Items.Add("0 - User");
                cp.Items.Add("1 - Enroller");
                cp.Items.Add("2 - Admin");
                cp.Items.Add("3 - Super admin");
                cp.SelectedIndex = AwalPrivilege(privAwal);

                Label l4 = new Label();
                l4.Text = "Privilege di atas 0 memberi hak mengelola mesin dan butuh peran administrator.";
                l4.Location = new Point(12, 350);
                l4.Size = new Size(596, 20);
                l4.ForeColor = Color.FromArgb(160, 60, 0);

                Button ok = new Button();
                ok.Text = "Konfirmasi";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(428, 398);
                ok.Size = new Size(90, 30);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(522, 398);
                batal.Size = new Size(86, 30);

                f.Controls.Add(l1);
                f.Controls.Add(g);
                f.Controls.Add(l2);
                f.Controls.Add(cn);
                f.Controls.Add(l3);
                f.Controls.Add(cp);

                Label l5 = new Label();
                l5.Location = new Point(12, 374);
                l5.Size = new Size(410, 20);
                if (string.IsNullOrEmpty(namaHris))
                {
                    l5.Text = "Nama HRIS: tidak ditemukan (atau id_finger dipakai lebih dari satu dokumen).";
                }
                else if (namaHris.Length > 24)
                {
                    l5.Text = "Nama HRIS: " + namaHris + " (" + namaHris.Length + " huruf, kemungkinan terpotong di mesin)";
                    l5.ForeColor = Color.FromArgb(160, 60, 0);
                }
                else
                {
                    l5.Text = "Nama HRIS: " + namaHris + " (" + namaHris.Length + " huruf)";
                }
                f.Controls.Add(l5);
                f.Controls.Add(l4);
                f.Controls.Add(ok);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(pemilik) != DialogResult.OK) { return false; }
                nama = cn.Text;
                privilege = cp.SelectedIndex;
                return true;
            }
        }
    }
}